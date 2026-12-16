using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using UnifiedStorage.Common.Game;
using UnifiedStorage.Common.Net;
using UnifiedStorage.Common.Storage;
using UnifiedStorage.Content.Items;

namespace UnifiedStorage.Common.Systems;

/// <summary>Makes the vanilla quick-stack button also reach nearby storage networks.</summary>
public class VanillaQuickStackSystem : ModSystem
{
    const int RangePx = 600;
    const int RangeTiles = RangePx / 16 + 2;
    const long DebounceMs = 250;
    static long lastRun;

    public override void Load() => On_Player.QuickStackAllChests += Hook;
    public override void Unload() => On_Player.QuickStackAllChests -= Hook;

    static void Hook(On_Player.orig_QuickStackAllChests orig, Player self)
    {
        orig(self);
        try
        {
            if (self.whoAmI == Main.myPlayer) QuickStackIntoNearbyNetworks();
        }
        catch (Exception e)
        {
            ModContent.GetInstance<UnifiedStorage>().Logger.Warn("quick stack into storage failed: " + e.Message);
        }
    }

    public static int QuickStackIntoNearbyNetworks()
    {
        long now = Environment.TickCount64;
        if (now - lastRun < DebounceMs) return 0;
        lastRun = now;

        Player player = Main.LocalPlayer;
        float cx = player.Center.X, cy = player.Center.Y;
        int px = (int)Math.Floor(cx / 16f), py = (int)Math.Floor(cy / 16f);
        int[] blocked = StorageBlocked.Types();
        var seen = new HashSet<(int, int)>();
        var online = new List<(int X, int Y)>();
        float r2 = RangePx * RangePx;
        bool similar = StackMode.IsSimilar;
        int moved = 0, networks = 0;

        for (int y = py - RangeTiles; y <= py + RangeTiles; y++)
        {
            if ((y & 1) != 0) continue;
            for (int x = px - RangeTiles; x <= px + RangeTiles; x++)
            {
                if ((x & 1) != 0) continue;
                float ddx = x * 16 + 8 - cx, ddy = y * 16 + 8 - cy;
                if (ddx * ddx + ddy * ddy > r2 || seen.Contains((x, y)) || !NetworkAccess.IsStorageTile(x, y)) continue;

                var session = NetworkAccess.Resolve(x, y);
                foreach (var key in session.Cells.Keys) seen.Add(key);
                if (NetRole.RemoteClient) { online.Add((x, y)); continue; }
                if (!session.Valid) continue;

                networks++;
                var inv = new PlayerInventory(player, blocked);
                moved += similar
                    ? Transfer.SimilarStack(session.Group, inv, t => ItemMetaCache.Of(t).Category)
                    : Transfer.QuickStack(session.Group, inv);
            }
        }

        if (NetRole.RemoteClient)
        {
            if (online.Count > 0) QuickStackOnline(online, similar, blocked);
            return 0;
        }

        if (moved > 0)
        {
            try { SoundEngine.PlaySound(SoundID.Grab); } catch { }
            string where = networks > 1 ? networks + " storage networks" : "storage";
            Say.Text($"{(similar ? "Similar stacked" : "Quick stacked")} {moved} items into {where}.", Say.Good);
        }
        return moved;
    }

    /// <summary>
    /// For a player who joined a world: asks the host for a copy of each nearby network, deposits into the copy with the usual logic,
    /// then asks the host to store what left the inventory. Anything that does not fit comes back.
    /// </summary>
    static void QuickStackOnline(List<(int X, int Y)> networks, bool similar, int[] blocked)
    {
        Player player = Main.LocalPlayer;
        int outstanding = networks.Count, moved = 0;

        void Done()
        {
            if (--outstanding > 0) return;
            if (moved <= 0) return;
            try { SoundEngine.PlaySound(SoundID.Grab); } catch { }
            string where = networks.Count > 1 ? networks.Count + " storage networks" : "storage";
            Say.Text($"{(similar ? "Similar stacked" : "Quick stacked")} {moved} items into {where}.", Say.Good);
        }

        void GiveBack(List<WireStack> stacks)
        {
            var mine = new PlayerInventory(player, blocked);
            foreach (var s in stacks)
            {
                int type = ItemIds.FromId(s.Id);
                if (type <= 0) continue;
                int placed = mine.Give(type, s.Prefix, s.Stack);
                if (placed < s.Stack) PlayerInventory.DropAtPlayer(player, type, s.Stack - placed);
            }
        }

        foreach (var (ax, ay) in networks)
        {
            int x = ax, y = ay;
            StorageNetClient.Request(Msg.Open, w => { w.Write(x); w.Write(y); w.Write(false); w.Write(false); },
                (ok, text, r) => Done(),
                session =>
                {
                    if (!session.Valid) { Done(); return; }
                    var rec = new RecordingInventory(player, new PlayerInventory(player, blocked));
                    if (similar) Transfer.SimilarStack(session.Group, rec, t => ItemMetaCache.Of(t).Category);
                    else Transfer.QuickStack(session.Group, rec);
                    List<WireStack> sent = rec.Removed();
                    if (sent.Count == 0) { Done(); return; }

                    StorageNetClient.Request(Msg.Deposit, w => { w.Write(x); w.Write(y); NetItems.Write(w, sent); }, (ok, text, r) =>
                    {
                        if (!ok || r == null) { GiveBack(sent); Done(); return; }
                        List<WireStack> left = NetItems.Read(r);
                        GiveBack(left);
                        moved += NetItems.Total(sent) - NetItems.Total(left);
                        Done();
                    });
                });
        }
    }
}
