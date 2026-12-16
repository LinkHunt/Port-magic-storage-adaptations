using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using UnifiedStorage.Common.Game;
using UnifiedStorage.Common.Storage;
using UnifiedStorage.Content.Items;
using UnifiedStorage.Content.TileEntities;
using UnifiedStorage.Content.Tiles;

namespace UnifiedStorage.Common.Net;

/// <summary>
/// The world owner's side of multiplayer storage: the phone host, or a dedicated server.
/// Players who joined the world ask for things here; items only ever move in this place, one request at a time.
/// What a player puts in or takes out of their own inventory they do themselves, the same way the game trusts them with it everywhere else.
/// </summary>
public static class StorageNetServer
{
    const int ChunkBytes = 30000;
    const int MaxStacks = 1500;
    const int MaxAmount = 1_000_000;
    const int OpenRangeTiles = 30;
    const uint RefreshTicks = 10;

    sealed class Viewer
    {
        public int X, Y;
        public ulong Sig;
    }

    /// <summary>Players with the storage screen open, and the block they opened it on.</summary>
    static readonly Dictionary<int, Viewer> viewers = new();
    static int snapshotId;

    static Mod Owner => ModContent.GetInstance<UnifiedStorage>();

    public static void Reset() => viewers.Clear();

    // ---- sending ---------------------------------------------------------------------------------------------------------------

    static ModPacket Packet(Msg type)
    {
        ModPacket p = Owner.GetPacket();
        p.Write((byte)type);
        return p;
    }

    static void Reply(int to, int req, bool ok, string text, Action<BinaryWriter> body = null)
    {
        ModPacket p = Packet(Msg.Reply);
        p.Write(req);
        p.Write(ok);
        p.Write(text ?? "");
        body?.Invoke(p);
        p.Send(to);
    }

    static void Fail(int to, int req, string text) => Reply(to, req, false, text);

    static void SendSnapshot(int to, int req, ResolvedNetwork net)
    {
        byte[] data;
        using (var ms = new MemoryStream())
        {
            using (var w = new BinaryWriter(ms, Encoding.UTF8, true)) Snapshot.Write(w, net);
            data = ms.ToArray();
        }

        int id = ++snapshotId;
        int count = Math.Max(1, (data.Length + ChunkBytes - 1) / ChunkBytes);
        for (int i = 0; i < count; i++)
        {
            int offset = i * ChunkBytes;
            int len = Math.Min(ChunkBytes, data.Length - offset);
            ModPacket p = Packet(Msg.Snapshot);
            p.Write(req);
            p.Write(id);
            p.Write(i);
            p.Write(count);
            p.Write(len);
            p.Write(data, offset, len);
            p.Send(to);
        }
    }

    /// <summary>Sends the player a fresh snapshot of the network they have open.</summary>
    static void Push(int who, bool force)
    {
        if (!viewers.TryGetValue(who, out Viewer v)) return;
        ResolvedNetwork net = NetworkAccess.Resolve(v.X, v.Y);
        ulong sig = Snapshot.Signature(net);
        if (!force && sig == v.Sig) return;
        v.Sig = sig;
        SendSnapshot(who, 0, net);
    }

    /// <summary>Called every game tick on the machine that serves players: sends snapshots to whoever has a network that changed.</summary>
    public static void Tick()
    {
        if (viewers.Count == 0 || Main.GameUpdateCount % RefreshTicks != 0) return;

        List<int> gone = null;
        foreach (int who in viewers.Keys)
            if (who < 0 || who >= Main.maxPlayers || !Main.player[who].active) (gone ??= new List<int>()).Add(who);
        if (gone != null) foreach (int who in gone) viewers.Remove(who);

        foreach (int who in viewers.Keys.ToList())
        {
            try { Push(who, false); }
            catch (Exception e) { Log.Info($"net: snapshot for player {who} failed: {e.Message}"); }
        }
    }

    // ---- receiving -------------------------------------------------------------------------------------------------------------

    public static void Handle(Msg type, BinaryReader r, int from)
    {
        if (from < 0 || from >= Main.maxPlayers || !Main.player[from].active) return;

        int req = r.ReadInt32();
        try { Dispatch(type, r, from, req); }
        catch (Exception e)
        {
            Log.Info($"net: {type} from player {from} failed: {e}");
            if (req != 0) Fail(from, req, "The host could not handle that.");
        }
    }

    static bool InWorld(int x, int y) => x >= 0 && y >= 0 && x < Main.maxTilesX && y < Main.maxTilesY;

    static bool TooFar(int who, int x, int y)
    {
        var c = Main.player[who].Center;
        double dx = c.X / 16.0 - x, dy = c.Y / 16.0 - y;
        return Math.Sqrt(dx * dx + dy * dy) > OpenRangeTiles;
    }

    static string WhyNot(ResolvedNetwork n) => n.Error switch
    {
        "MultipleHearts" => "More than one Storage Heart is connected.",
        "NoHeart" => "No Storage Heart is connected.",
        _ => "This storage network cannot be used right now.",
    };

    /// <summary>The usable network that touches this block, or null after telling the player why not.</summary>
    static ResolvedNetwork Network(int who, int req, int x, int y)
    {
        if (!InWorld(x, y) || !NetworkAccess.IsStorageTile(x, y))
        {
            Fail(who, req, "That storage block is not there anymore.");
            return null;
        }
        ResolvedNetwork net = NetworkAccess.Resolve(x, y);
        if (!net.Valid)
        {
            Fail(who, req, WhyNot(net));
            return null;
        }
        return net;
    }

    static List<WireStack> ReadStacks(BinaryReader r)
    {
        List<WireStack> list = NetItems.Read(r);
        if (list.Count > MaxStacks) throw new InvalidDataException("too many stacks in one request");
        return list;
    }

    static void Dispatch(Msg type, BinaryReader r, int who, int req)
    {
        switch (type)
        {
            case Msg.Open: OnOpen(r, who, req); return;
            case Msg.Close: viewers.Remove(who); return;
            case Msg.Refresh: Push(who, true); return;
            case Msg.Deposit: OnDeposit(r, who, req); return;
            case Msg.Withdraw: OnWithdraw(r, who, req); return;
            case Msg.CraftTake: OnCraftTake(r, who, req); return;
            case Msg.Install: OnInstall(r, who, req); return;
            case Msg.RemoveStation: OnRemoveStation(r, who, req); return;
            case Msg.UnitUpgrade: OnUnitUpgrade(r, who, req); return;
            case Msg.UnitToggle: OnUnitToggle(r, who, req); return;
            case Msg.UnitExtract: OnUnitExtract(r, who, req); return;
            case Msg.UnitPour: OnUnitPour(r, who, req); return;
            case Msg.LinkRemote: OnLinkRemote(r, who, req); return;
        }
    }

    static void OnOpen(BinaryReader r, int who, int req)
    {
        int x = r.ReadInt32(), y = r.ReadInt32();
        bool remote = r.ReadBoolean(), subscribe = r.ReadBoolean();

        if (!InWorld(x, y) || !NetworkAccess.IsStorageTile(x, y)) { Fail(who, req, "That storage block is not there anymore."); return; }
        if (!remote && TooFar(who, x, y)) { Fail(who, req, "You are too far from that storage block."); return; }

        ResolvedNetwork net = NetworkAccess.Resolve(x, y);
        if (!net.Valid && net.Error != "NoHeart" && net.Error != "MultipleHearts") { Fail(who, req, WhyNot(net)); return; }

        if (subscribe) viewers[who] = new Viewer { X = x, Y = y, Sig = Snapshot.Signature(net) };
        SendSnapshot(who, req, net);
    }

    /// <summary>Stores what the player took out of their inventory. Whatever does not fit is sent back.</summary>
    static void OnDeposit(BinaryReader r, int who, int req)
    {
        int x = r.ReadInt32(), y = r.ReadInt32();
        List<WireStack> stacks = ReadStacks(r);
        ResolvedNetwork net = Network(who, req, x, y);
        if (net == null) return;

        var blocked = new HashSet<int>(StorageBlocked.Types());
        var left = new List<WireStack>();
        foreach (WireStack s in stacks)
        {
            int type = ItemIds.FromId(s.Id);
            if (type <= 0 || s.Stack <= 0 || blocked.Contains(type)) { left.Add(s); continue; }
            int rest = net.Group.Insert(type, s.Prefix, Math.Min(s.Stack, MaxAmount));
            if (rest > 0) left.Add(new WireStack(s.Id, s.Prefix, rest));
        }
        Reply(who, req, true, "", w => NetItems.Write(w, NetItems.Merge(left)));
        Push(who, true);
    }

    static void OnWithdraw(BinaryReader r, int who, int req)
    {
        int x = r.ReadInt32(), y = r.ReadInt32();
        List<WireStack> stacks = ReadStacks(r);
        ResolvedNetwork net = Network(who, req, x, y);
        if (net == null) return;

        var taken = new List<WireStack>();
        foreach (WireStack s in stacks)
        {
            int type = ItemIds.FromId(s.Id);
            if (type <= 0 || s.Stack <= 0) continue;
            foreach (StoredSlot part in net.Group.Extract(type, Math.Min(s.Stack, MaxAmount), s.Prefix))
                taken.Add(NetItems.Of(type, part.Prefix, part.Stack));
        }
        Reply(who, req, true, "", w => NetItems.Write(w, NetItems.Merge(taken)));
        Push(who, true);
    }

    /// <summary>Removes crafting ingredients, all or nothing.</summary>
    static void OnCraftTake(BinaryReader r, int who, int req)
    {
        int x = r.ReadInt32(), y = r.ReadInt32();
        List<WireStack> stacks = ReadStacks(r);
        ResolvedNetwork net = Network(who, req, x, y);
        if (net == null) return;
        if (!net.HasCrafting) { Fail(who, req, "No Storage Crafting Interface is connected."); return; }

        var need = new Dictionary<int, int>();
        foreach (WireStack s in stacks)
        {
            int type = ItemIds.FromId(s.Id);
            if (type <= 0 || s.Stack <= 0) { Fail(who, req, "That item is not known here."); return; }
            need[type] = need.GetValueOrDefault(type) + Math.Min(s.Stack, MaxAmount);
        }
        foreach (var kv in need)
        {
            if (net.Group.Count(kv.Key) < kv.Value)
            {
                Fail(who, req, "The network no longer has those ingredients.");
                Push(who, true);
                return;
            }
        }
        foreach (var kv in need) net.Group.Extract(kv.Key, kv.Value);
        Reply(who, req, true, "");
        Push(who, true);
    }

    static void OnInstall(BinaryReader r, int who, int req)
    {
        int x = r.ReadInt32(), y = r.ReadInt32();
        byte kind = r.ReadByte();
        string id = r.ReadString();
        int count = r.ReadInt32();
        ResolvedNetwork net = Network(who, req, x, y);
        if (net == null) return;

        int type = ItemIds.FromId(id);
        StorageHeartEntity heart = net.Heart;
        int done = 0;
        if (type > 0 && count > 0)
        {
            if (kind == 0)
            {
                if (!heart.Stations.Contains(type) && heart.StationSlotsFree > 0)
                {
                    heart.Stations.Add(type);
                    done = 1;
                }
            }
            else if (RecipeBook.GraveyardItemTypes().Contains(type))
            {
                done = Math.Max(0, Math.Min(count, StorageDefs.GraveyardRequired - heart.Graves.Count));
                for (int k = 0; k < done; k++) heart.Graves.Add(type);
            }
        }
        Reply(who, req, done > 0, done > 0 ? "" : "The Storage Heart cannot take that.", w => w.Write(done));
        Push(who, true);
    }

    static void OnRemoveStation(BinaryReader r, int who, int req)
    {
        int x = r.ReadInt32(), y = r.ReadInt32();
        byte kind = r.ReadByte();
        int type = ItemIds.FromId(r.ReadString());
        ResolvedNetwork net = Network(who, req, x, y);
        if (net == null) return;

        List<int> list = kind == 0 ? net.Heart.Stations : net.Heart.Graves;
        int at = type > 0 ? list.IndexOf(type) : -1;
        if (at < 0)
        {
            Fail(who, req, "That is no longer installed.");
            Push(who, true);
            return;
        }
        list.RemoveAt(at);
        Reply(who, req, true, "");
        Push(who, true);
    }

    static bool FindUnit(int who, int req, int x, int y, out StorageUnitEntity unit)
    {
        unit = null;
        if (InWorld(x, y) && TileEntity.TryGet(x, y, out unit)) return true;
        Fail(who, req, "That Storage Unit is not there anymore.");
        return false;
    }

    static void OnUnitUpgrade(BinaryReader r, int who, int req)
    {
        int x = r.ReadInt32(), y = r.ReadInt32();
        string name = r.ReadString();
        if (!FindUnit(who, req, x, y, out StorageUnitEntity unit)) return;

        StorageUpgradeDef? up = StorageDefs.UpgradeFor(name);
        if (up == null) { Fail(who, req, "That is not a storage upgrade."); return; }
        if (unit.Tier != up.Value.Requires)
        {
            Fail(who, req, $"That upgrade needs a {StorageDefs.TierName(up.Value.Requires)} Storage Unit; this one is {StorageDefs.TierName(unit.Tier)}.");
            return;
        }
        unit.SetTier(up.Value.Gives);
        Reply(who, req, true, $"Storage Unit upgraded to {StorageDefs.TierName(unit.Tier)}: {unit.Capacity} slots. Items kept.");
        Push(who, true);
    }

    static void OnUnitToggle(BinaryReader r, int who, int req)
    {
        int x = r.ReadInt32(), y = r.ReadInt32();
        if (!FindUnit(who, req, x, y, out StorageUnitEntity unit)) return;

        unit.Inactive = !unit.Inactive;
        bool off = unit.Inactive;
        Reply(who, req, true, off ? "Storage Unit switched off. Its items are left out of the network." : "Storage Unit switched on.", w => w.Write(off));
        Push(who, true);
    }

    static void OnUnitExtract(BinaryReader r, int who, int req)
    {
        int x = r.ReadInt32(), y = r.ReadInt32();
        if (!FindUnit(who, req, x, y, out StorageUnitEntity unit)) return;
        if (unit.Store.Used <= 0) { Fail(who, req, "This Storage Unit is empty."); return; }

        int tier = unit.Tier;
        List<WireStack> stacks = NetItems.Of(unit.Store);
        unit.Store = new ItemStore(unit.Capacity, ItemIds.MaxStackOf);
        Reply(who, req, true, "", w =>
        {
            w.Write(tier);
            NetItems.Write(w, stacks);
        });
        Push(who, true);
    }

    static void OnUnitPour(BinaryReader r, int who, int req)
    {
        int x = r.ReadInt32(), y = r.ReadInt32();
        List<WireStack> stacks = ReadStacks(r);
        if (!FindUnit(who, req, x, y, out StorageUnitEntity unit)) return;

        if (stacks.Count <= 0) { Fail(who, req, "This core holds nothing."); return; }
        if (unit.Store.Used > 0) { Fail(who, req, "Pour a core into an empty Storage Unit."); return; }
        if (stacks.Count > unit.Capacity) { Fail(who, req, $"This core needs {stacks.Count} slots but the unit has {unit.Capacity}. Upgrade the unit first."); return; }

        var store = new ItemStore(unit.Capacity, ItemIds.MaxStackOf);
        NetItems.Fill(store, stacks);
        unit.Store = store;
        Reply(who, req, true, $"Poured {store.Used} slots into the Storage Unit.");
        Push(who, true);
    }

    static void OnLinkRemote(BinaryReader r, int who, int req)
    {
        int x = r.ReadInt32(), y = r.ReadInt32(), hx = r.ReadInt32(), hy = r.ReadInt32();
        if (!InWorld(x, y) || !TileEntity.TryGet(x, y, out RemoteAccessEntity block)) { Fail(who, req, "That Remote Access block is not there anymore."); return; }
        if (!InWorld(hx, hy)) { Fail(who, req, "The linked Storage Heart is gone."); return; }

        Tile heart = Main.tile[hx, hy];
        if (!heart.HasTile || heart.TileType != ModContent.TileType<StorageHeartTile>()) { Fail(who, req, "The linked Storage Heart is gone."); return; }

        block.HeartX = hx;
        block.HeartY = hy;
        NetMessage.SendData(MessageID.TileEntitySharing, -1, -1, default, block.ID);
        Reply(who, req, true, $"Remote Access linked to the Storage Heart at {hx}, {hy}.");
    }
}
