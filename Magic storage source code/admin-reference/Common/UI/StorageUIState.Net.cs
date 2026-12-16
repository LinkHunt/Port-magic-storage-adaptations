using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using UnifiedStorage.Common.Game;
using UnifiedStorage.Common.Net;
using UnifiedStorage.Common.Storage;

namespace UnifiedStorage.Common.UI;

/// <summary>
/// The storage screen of a player who joined a world. The screen works on a copy of the network (a snapshot), so the same deposit and crafting
/// logic runs on the copy at once, and the host is told what to do for real. The host answers with what did not fit and sends a new copy.
/// </summary>
public partial class StorageUIState
{
    static bool Online => NetRole.RemoteClient;

    bool Anchored(out int x, out int y)
    {
        var a = Host.Anchor;
        x = a?.X ?? 0;
        y = a?.Y ?? 0;
        return a != null;
    }

    PlayerInventory FreshInv() => new(Main.LocalPlayer, blocked);

    /// <summary>Puts stacks into the inventory. What does not fit is dropped at the player.</summary>
    void GiveBack(IEnumerable<WireStack> stacks)
    {
        var mine = FreshInv();
        foreach (WireStack s in stacks)
        {
            int type = ItemIds.FromId(s.Id);
            if (type <= 0 || s.Stack <= 0) continue;
            int placed = mine.Give(type, s.Prefix, s.Stack);
            if (placed < s.Stack) PlayerInventory.DropAtPlayer(Main.LocalPlayer, type, s.Stack - placed);
        }
    }

    void Fail(string text)
    {
        Flash(text, "bad");
        Refresh(true);
    }

    /// <summary>
    /// Runs a deposit (the game's own deposit logic) on the copy of the network, then asks the host to store what left the inventory.
    /// The items are out of the inventory before the host answers, so they cannot be used twice.
    /// </summary>
    void MpDeposit(Func<StorageGroup, IInventory, int> run, string none, string verb)
    {
        var s = Session;
        if (s == null || !s.Valid || !Anchored(out int x, out int y)) return;

        var rec = new RecordingInventory(Main.LocalPlayer, inv);
        run(s.Group, rec);
        List<WireStack> sent = rec.Removed();
        if (sent.Count == 0)
        {
            Flash(none, "warn");
            return;
        }

        SoundEngine.PlaySound(SoundID.Grab);
        StorageNetClient.Request(Msg.Deposit, w => { w.Write(x); w.Write(y); NetItems.Write(w, sent); }, (ok, text, r) =>
        {
            if (!ok || r == null)
            {
                GiveBack(sent);
                Fail(text);
                return;
            }
            List<WireStack> left = NetItems.Read(r);
            GiveBack(left);
            int moved = NetItems.Total(sent) - NetItems.Total(left);
            Flash(moved > 0 ? $"{verb} {moved} items" : "No room for that in the network", moved > 0 ? "good" : "warn");
            Refresh(true);
        });
    }

    /// <summary>Asks the host for items and puts what comes back into the inventory. What does not fit goes back into the network.</summary>
    void MpWithdraw(List<WireStack> want, string what)
    {
        if (want.Count == 0) { Flash("Your inventory is full", "warn"); return; }
        if (!Anchored(out int x, out int y)) return;

        StorageNetClient.Request(Msg.Withdraw, w => { w.Write(x); w.Write(y); NetItems.Write(w, want); }, (ok, text, r) =>
        {
            if (!ok || r == null) { Fail(text); return; }
            List<WireStack> got = NetItems.Read(r);
            var mine = FreshInv();
            var left = new List<WireStack>();
            int placed = 0;
            foreach (WireStack st in got)
            {
                int type = ItemIds.FromId(st.Id);
                if (type <= 0) continue;
                int n = mine.Give(type, st.Prefix, st.Stack);
                placed += n;
                if (n < st.Stack) left.Add(new WireStack(st.Id, st.Prefix, st.Stack - n));
            }
            if (left.Count > 0) ReturnToNetwork(left);
            if (placed > 0) SoundEngine.PlaySound(SoundID.Grab);
            Flash(placed > 0 ? $"Took {placed} {what}" : "Your inventory is full", placed > 0 ? "good" : "warn");
            Refresh(true);
        });
    }

    void ReturnToNetwork(List<WireStack> stacks)
    {
        if (!Anchored(out int x, out int y)) { GiveBack(stacks); return; }
        StorageNetClient.Request(Msg.Deposit, w => { w.Write(x); w.Write(y); NetItems.Write(w, stacks); }, (ok, text, r) =>
        {
            if (!ok || r == null) { GiveBack(stacks); return; }
            GiveBack(NetItems.Read(r));
        });
    }

    void MpTake(int type, int prefix, int want)
    {
        int n = Math.Min(want, inv.Room(type, prefix));
        MpWithdraw(n > 0 ? new List<WireStack> { NetItems.Of(type, prefix, n) } : new List<WireStack>(), ItemMetaCache.NameOf(type));
    }

    void MpLootAll()
    {
        var s = Session;
        if (s == null || !s.Valid) return;
        var want = new List<WireStack>();
        foreach (var e in s.Group.Entries())
        {
            int n = Math.Min(e.Stack, inv.Room(e.Type, e.Prefix));
            if (n > 0) want.Add(NetItems.Of(e.Type, e.Prefix, n));
        }
        if (want.Count == 0 && s.Group.Used == 0) { Flash("The network is empty", "warn"); return; }
        MpWithdraw(want, "items");
    }

    /// <summary>Crafts on the copy (taking ingredients from the network copy first, then the inventory), then asks the host for the network's part.</summary>
    void MpCraft(RecipeDesc desc, RecipeCtx ctx, int times)
    {
        var s = Session;
        if (!Anchored(out int x, out int y)) return;

        var pools = new NetPools(s.Group, inv);
        var made = new List<(int Type, int Stack)>();
        var result = RecipeLogic.Craft(desc, ctx, times, pools, (type, stack) => made.Add((type, stack)));
        if (!result.Ok)
        {
            string why = result.Reason switch
            {
                "Station" => "missing station", "Condition" => "requirement not met",
                "Ingredients" => "not enough ingredients", "Changed" => "contents changed", _ => result.Reason,
            };
            AfterChange("Could not craft: " + why, "bad");
            return;
        }

        List<WireStack> fromStorage = pools.FromStorage();
        List<WireStack> fromInventory = pools.FromInventory();
        string name = ItemMetaCache.NameOf(desc.ResultType);
        int total = desc.ResultStack * times;

        void Deliver()
        {
            var mine = FreshInv();
            var drop = Transfer.MakeDeliver(mine, ItemIds.MaxStackOf, (type, count) => PlayerInventory.DropAtPlayer(Main.LocalPlayer, type, count));
            foreach (var m in made) drop(m.Type, m.Stack);
            RecipeBook.NotifyCrafted(desc, times);
            SoundEngine.PlaySound(SoundID.Grab);
            Flash($"Crafted {name} x{total}", "good");
            Refresh(true);
        }

        if (fromStorage.Count == 0) { Deliver(); return; }

        StorageNetClient.Request(Msg.CraftTake, w => { w.Write(x); w.Write(y); NetItems.Write(w, fromStorage); }, (ok, text, r) =>
        {
            if (ok) { Deliver(); return; }
            GiveBack(fromInventory);
            Fail("Could not craft: " + text);
        });
    }

    /// <summary>Installs a station or gravestones from an inventory slot. The items leave the inventory first and come back if the host refuses.</summary>
    bool MpInstall(int slot, int type, byte kind, int count)
    {
        if (!Anchored(out int x, out int y)) return false;
        int got = inv.Take(slot, count);
        if (got < 1) return false;

        string id = ItemIds.ToId(type);
        StorageNetClient.Request(Msg.Install, w => { w.Write(x); w.Write(y); w.Write(kind); w.Write(id); w.Write(got); }, (ok, text, r) =>
        {
            int done = ok && r != null ? r.ReadInt32() : 0;
            if (done < got) GiveBack(new[] { new WireStack(id, 0, got - done) });
            if (done > 0)
            {
                SoundEngine.PlaySound(SoundID.Item37);
                Flash("Installed " + ItemMetaCache.NameOf(type), "good");
                Refresh(true);
            }
            else Fail(string.IsNullOrEmpty(text) ? "That could not be installed." : text);
        });
        return true;
    }

    void MpRemoveStation(byte kind, int type)
    {
        if (!Anchored(out int x, out int y)) return;
        string id = ItemIds.ToId(type);
        StorageNetClient.Request(Msg.RemoveStation, w => { w.Write(x); w.Write(y); w.Write(kind); w.Write(id); }, (ok, text, r) =>
        {
            if (!ok) { Fail(text); return; }
            GiveBack(new[] { new WireStack(id, 0, 1) });
            Flash("Removed " + ItemMetaCache.NameOf(type), "text");
            Refresh(true);
        });
    }
}
