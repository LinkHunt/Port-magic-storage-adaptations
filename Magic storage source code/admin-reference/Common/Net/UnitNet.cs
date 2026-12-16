using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader.IO;
using UnifiedStorage.Common.Game;
using UnifiedStorage.Common.Storage;
using UnifiedStorage.Content.Items;
using UnifiedStorage.Content.TileEntities;

namespace UnifiedStorage.Common.Net;

/// <summary>What the tools and upgrades do for a player who joined a world: the host changes the unit, this player's item is used up or handed over here.</summary>
public static class UnitNet
{
    static PlayerInventory Inv() => new(Main.LocalPlayer, StorageBlocked.Types());

    static void UseUp(Item held)
    {
        held.stack -= 1;
        if (held.stack <= 0)
        {
            held.SetDefaults(0, default);
            held.stack = 0;
        }
    }

    static void GiveBack(int type)
    {
        if (Inv().Give(type, 0, 1) < 1) PlayerInventory.DropAtPlayer(Main.LocalPlayer, type, 1);
    }

    static List<WireStack> ToWire(List<TagCompound> data)
    {
        var list = new List<WireStack>();
        foreach (TagCompound e in data) list.Add(new WireStack(e.GetString("i"), e.GetInt("p"), e.GetInt("s")));
        return list;
    }

    static List<TagCompound> ToTags(IEnumerable<WireStack> stacks)
    {
        var list = new List<TagCompound>();
        foreach (WireStack s in stacks) list.Add(new TagCompound { ["i"] = s.Id, ["p"] = s.Prefix, ["s"] = s.Stack });
        return list;
    }

    static Item MakeCore(int tier, List<TagCompound> data)
    {
        var item = new Item();
        item.SetDefaults(StorageCoreBase.TypeForTier(tier), default);
        if (item.ModItem is StorageCoreBase core) core.Fill(data);
        return item;
    }

    public static void Upgrade(int x, int y, Item held, StorageUpgradeDef up)
    {
        int type = held.type;
        string name = held.ModItem.Name;
        UseUp(held);
        StorageNetClient.Request(Msg.UnitUpgrade, w => { w.Write(x); w.Write(y); w.Write(name); }, (ok, text, r) =>
        {
            if (ok) SoundEngine.PlaySound(SoundID.Item37);
            else GiveBack(type);
            Say.Text(text, ok ? Say.Good : Say.Bad);
        });
    }

    public static void Toggle(StorageUnitEntity unit)
    {
        int x = unit.Position.X, y = unit.Position.Y;
        StorageNetClient.Request(Msg.UnitToggle, w => { w.Write(x); w.Write(y); }, (ok, text, r) =>
        {
            if (ok) SoundEngine.PlaySound(SoundID.Mech);
            Say.Text(text, !ok ? Say.Bad : r != null && r.ReadBoolean() ? Say.Warn : Say.Good);
        });
    }

    public static void Extract(StorageUnitEntity unit)
    {
        if (unit.UsedSlots <= 0)
        {
            Say.Text("This Storage Unit is empty.", Say.Warn);
            return;
        }
        if (!Inv().HasFreeSlot())
        {
            Say.Text("Free an inventory slot first: the core needs a place to go.", Say.Warn);
            return;
        }

        int x = unit.Position.X, y = unit.Position.Y;
        StorageNetClient.Request(Msg.UnitExtract, w => { w.Write(x); w.Write(y); }, (ok, text, r) =>
        {
            if (!ok || r == null)
            {
                Say.Text(text, Say.Bad);
                return;
            }
            int tier = r.ReadInt32();
            List<WireStack> stacks = NetItems.Read(r);
            List<TagCompound> data = ToTags(stacks);
            Item core = MakeCore(tier, data);
            if (!Inv().GiveWhole(core))
            {
                // No room any more: put everything back into the unit rather than lose it.
                StorageNetClient.Request(Msg.UnitPour, w => { w.Write(x); w.Write(y); NetItems.Write(w, stacks); }, (ok2, text2, r2) => { });
                Say.Text("Your inventory filled up, so the items stayed in the unit.", Say.Warn);
                return;
            }
            SoundEngine.PlaySound(SoundID.Item37);
            Say.Text($"Moved {stacks.Count} slots into a {core.Name}. Tap an empty Storage Unit with it to pour them back.", Say.Good);
        });
    }

    public static void Pour(Item held, StorageCoreBase core, StorageUnitEntity unit)
    {
        if (core.Slots <= 0) { Say.Text("This core holds nothing.", Say.Warn); return; }
        if (unit.UsedSlots > 0) { Say.Text("Pour a core into an empty Storage Unit.", Say.Warn); return; }
        if (core.Slots > unit.Capacity)
        {
            Say.Text($"This core needs {core.Slots} slots but the unit has {unit.Capacity}. Upgrade the unit first.", Say.Bad);
            return;
        }

        int tier = core.Tier;
        List<TagCompound> data = core.Data;
        List<WireStack> stacks = ToWire(data);
        int x = unit.Position.X, y = unit.Position.Y;
        UseUp(held);
        StorageNetClient.Request(Msg.UnitPour, w => { w.Write(x); w.Write(y); NetItems.Write(w, stacks); }, (ok, text, r) =>
        {
            if (ok) SoundEngine.PlaySound(SoundID.Item37);
            else if (!Inv().GiveWhole(MakeCore(tier, data))) PlayerInventory.DropAtPlayer(Main.LocalPlayer, StorageCoreBase.TypeForTier(tier), 1);
            Say.Text(text, ok ? Say.Good : Say.Bad);
        });
    }

    public static void LinkRemote(int x, int y, int heartX, int heartY)
    {
        StorageNetClient.Request(Msg.LinkRemote, w => { w.Write(x); w.Write(y); w.Write(heartX); w.Write(heartY); },
            (ok, text, r) => Say.Text(text, ok ? Say.Good : Say.Bad));
    }
}
