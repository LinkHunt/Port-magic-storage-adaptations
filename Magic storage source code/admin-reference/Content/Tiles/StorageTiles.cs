using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;
using UnifiedStorage.Common.Game;
using UnifiedStorage.Common.Net;
using UnifiedStorage.Common.Storage;
using UnifiedStorage.Common.Systems;
using UnifiedStorage.Content.Items;
using UnifiedStorage.Content.TileEntities;

namespace UnifiedStorage.Content.Tiles;

internal static class StorageTileKit
{
    /// <summary>Shared tile setup: every storage block uses it.</summary>
    public static void Define(ModTile tile, Color map, bool big = true, PlacementHook hook = default)
    {
        int type = tile.Type;
        Main.tileFrameImportant[type] = true;
        Main.tileSolid[type] = false;
        Main.tileLavaDeath[type] = false;
        TileID.Sets.DisableSmartCursor[type] = true;
        TileID.Sets.PreventsTileRemovalIfOnTopOfIt[type] = true;

        TileObjectData.newTile.CopyFrom(big ? TileObjectData.Style2x2 : TileObjectData.Style1x1);
        if (big) TileObjectData.newTile.CoordinateHeights = [16, 18];

        // Storage blocks can be placed anywhere and link up by adjacency, so no anchors.
        TileObjectData.newTile.AnchorBottom = AnchorData.Empty;
        TileObjectData.newTile.AnchorTop = AnchorData.Empty;
        TileObjectData.newTile.AnchorLeft = AnchorData.Empty;
        TileObjectData.newTile.AnchorRight = AnchorData.Empty;

        if (hook.hook != null) TileObjectData.newTile.HookPostPlaceMyPlayer = hook;
        TileObjectData.addTile(type);

        tile.AddMapEntry(map, tile.CreateMapEntryName());
    }

    public static void Icon(int itemType)
    {
        Player p = Main.LocalPlayer;
        p.noThrow = 2;
        p.cursorItemIconEnabled = true;
        p.cursorItemIconID = itemType;
    }

    public static bool Open(int i, int j, string tab)
    {
        ModContent.GetInstance<StorageSystem>().Open(i, j, tab, false);
        return true;
    }

    public static string NetworkLine(int i, int j)
    {
        try
        {
            var n = NetworkAccess.Connected(i, j);
            if (n.Units.Count < 2) return null;
            string line = $"Connected: {n.Units.Count} units combine into {n.Used}/{n.Capacity} slots.";
            return n.HasHeart ? line : line + " Add a Storage Heart to use them.";
        }
        catch { return null; }
    }
}

public class StorageHeartTile : ModTile
{
    public override void SetStaticDefaults()
        => StorageTileKit.Define(this, new Color(200, 60, 80), true,
            ModContent.GetInstance<StorageHeartEntity>().Generic_HookPostPlaceMyPlayer);

    public override void MouseOver(int i, int j) => StorageTileKit.Icon(ModContent.ItemType<StorageHeart>());

    public override bool RightClick(int i, int j)
    {
        Item held = Main.LocalPlayer.HeldItem;
        if (held.type > 0 && held.ModItem is IHeartLink link)
        {
            Point16 top = TileObjectData.TopLeft(i, j);
            link.LinkTo(top.X, top.Y);
            return true;
        }
        return StorageTileKit.Open(i, j, "storage");
    }

    public override void KillMultiTile(int i, int j, int frameX, int frameY)
    {
        if (TileEntity.TryGet(i, j, out StorageHeartEntity e) && NetRole.Direct)
        {
            foreach (int t in e.Stations.Concat(e.Graves))
                Item.NewItem(new EntitySource_TileBreak(i, j), new Microsoft.Xna.Framework.Rectangle(i * 16, j * 16, 32, 32), t, 1, 0, Terraria.NewItemOwnership.None);
        }
        ModContent.GetInstance<StorageHeartEntity>().Kill(i, j);
    }
}

public class StorageUnitTile : ModTile
{
    public override void SetStaticDefaults()
        => StorageTileKit.Define(this, new Color(120, 130, 170), true,
            ModContent.GetInstance<StorageUnitEntity>().Generic_HookPostPlaceMyPlayer);

    public override void SetDrawPositions(int i, int j, ref int width, ref int offsetY, ref int height, ref short tileFrameX, ref short tileFrameY)
    {
        if (TileEntity.TryGet(i, j, out StorageUnitEntity e))
        {
            int used = e.UsedSlots;
            int fullness = used <= 0 ? 0 : used >= e.Capacity ? 2 : 1;
            tileFrameX += (short)(Math.Min(e.Tier, 6) * 36 + fullness * 252);
        }
    }

    public override bool CanKillTile(int i, int j, ref bool blockDamaged)
    {
        if (TileEntity.TryGet(i, j, out StorageUnitEntity e) && e.UsedSlots > 0)
        {
            if (!Main.dedServ)
                Say.Text("Empty this Storage Unit before breaking it.", Say.Warn);
            return false;
        }
        return true;
    }

    public override void MouseOver(int i, int j) => StorageTileKit.Icon(ModContent.ItemType<Items.StorageUnit>());

    public override bool RightClick(int i, int j)
    {
        if (!TileEntity.TryGet(i, j, out StorageUnitEntity e)) return true;

        Item held = Main.LocalPlayer.HeldItem;
        if (held.type > 0 && UnitTools.TryUse(held, e)) return true;

        StorageUpgradeDef? up = held.type >= ItemID.Count && held.ModItem != null
            ? StorageDefs.UpgradeFor(held.ModItem.Name)
            : null;

        if (up == null)
        {
            Say.Text($"Storage Unit ({StorageDefs.TierName(e.Tier)}): {e.UsedSlots}/{e.Capacity} slots used."
                + (e.Inactive ? " It is switched off." : " Hold an upgrade and tap to apply it."), Say.Accent);
            string line = StorageTileKit.NetworkLine(i, j);
            if (line != null) Say.Text(line, Say.Accent);
            return true;
        }

        if (e.Tier != up.Value.Requires)
        {
            Say.Text($"That upgrade needs a {StorageDefs.TierName(up.Value.Requires)} Storage Unit; this one is {StorageDefs.TierName(e.Tier)}.", Say.Bad);
            return true;
        }

        if (NetRole.RemoteClient)
        {
            UnitNet.Upgrade(i, j, held, up.Value);
            return true;
        }

        e.SetTier(up.Value.Gives);
        held.stack -= 1;
        if (held.stack <= 0)
        {
            held.SetDefaults(0, default);
            held.stack = 0;
        }
        SoundEngine.PlaySound(SoundID.Item37);
        Say.Text($"Storage Unit upgraded to {StorageDefs.TierName(e.Tier)}: {e.Capacity} slots. Items kept.", Say.Good);
        string net = StorageTileKit.NetworkLine(i, j);
        if (net != null) Say.Text(net, Say.Accent);
        return true;
    }

    public override void KillMultiTile(int i, int j, int frameX, int frameY)
        => ModContent.GetInstance<StorageUnitEntity>().Kill(i, j);
}

public class StorageConnectorTile : ModTile
{
    public override void SetStaticDefaults()
        => StorageTileKit.Define(this, new Color(150, 150, 160), false);
}

public class StorageAccessTile : ModTile
{
    public override void SetStaticDefaults() => StorageTileKit.Define(this, new Color(240, 200, 60));
    public override void MouseOver(int i, int j) => StorageTileKit.Icon(ModContent.ItemType<StorageAccess>());
    public override bool RightClick(int i, int j) => StorageTileKit.Open(i, j, "storage");
}

/// <summary>Opens a linked Storage Heart's network from wherever it is placed. Link it by tapping it with a linked Locator.</summary>
public class RemoteAccessTile : ModTile
{
    public override void SetStaticDefaults()
        => StorageTileKit.Define(this, new Color(220, 80, 80), true,
            ModContent.GetInstance<RemoteAccessEntity>().Generic_HookPostPlaceMyPlayer);

    public override void MouseOver(int i, int j) => StorageTileKit.Icon(ModContent.ItemType<RemoteAccess>());

    public override bool RightClick(int i, int j)
    {
        if (!TileEntity.TryGet(i, j, out RemoteAccessEntity e)) return true;

        Item held = Main.LocalPlayer.HeldItem;
        if (held.type > 0 && held.ModItem is IHeartLink link && (held.ModItem is Locator || held.ModItem is StorageRemote))
        {
            if (!link.TryGetLink(out int hx, out int hy))
            {
                Say.Text("That item is not linked to a Storage Heart yet.", Say.Warn);
                return true;
            }
            if (NetRole.RemoteClient)
            {
                UnitNet.LinkRemote(i, j, hx, hy);
                return true;
            }
            e.HeartX = hx;
            e.HeartY = hy;
            Say.Text($"Remote Access linked to the Storage Heart at {hx}, {hy}.", Say.Good);
            return true;
        }

        if (!e.Linked)
        {
            Say.Text("Not linked. Tap it while holding a Locator that is linked to a Storage Heart.", Say.Warn);
            return true;
        }

        // A player who joined a world may not have the heart's part of the world loaded, so the host checks it.
        Tile heart = Main.tile[e.HeartX, e.HeartY];
        if (NetRole.Direct && (!heart.HasTile || heart.TileType != ModContent.TileType<StorageHeartTile>()))
        {
            Say.Text("The linked Storage Heart is gone.", Say.Bad);
            return true;
        }

        ModContent.GetInstance<StorageSystem>().Open(e.HeartX, e.HeartY, "storage", true);
        return true;
    }

    public override void KillMultiTile(int i, int j, int frameX, int frameY)
        => ModContent.GetInstance<RemoteAccessEntity>().Kill(i, j);
}

public class StorageCraftingTile : ModTile
{
    public override void SetStaticDefaults() => StorageTileKit.Define(this, new Color(70, 110, 220));
    public override void MouseOver(int i, int j) => StorageTileKit.Icon(ModContent.ItemType<StorageCraftingInterface>());
    public override bool RightClick(int i, int j) => StorageTileKit.Open(i, j, "crafting");
}

/// <summary>What the Storage Deactivator, Storage Extractor and Storage Cores do when held and tapped on a Storage Unit.</summary>
internal static class UnitTools
{
    public static bool TryUse(Item held, StorageUnitEntity unit)
    {
        if (held.ModItem is StorageDeactivator) { Toggle(unit); return true; }
        if (held.ModItem is StorageExtractor) { Extract(unit); return true; }
        if (held.ModItem is StorageCoreBase core) { Pour(held, core, unit); return true; }
        return false;
    }

    static void Toggle(StorageUnitEntity unit)
    {
        if (NetRole.RemoteClient) { UnitNet.Toggle(unit); return; }
        unit.Inactive = !unit.Inactive;
        SoundEngine.PlaySound(SoundID.Mech);
        Say.Text(unit.Inactive
            ? "Storage Unit switched off. Its items are left out of the network."
            : "Storage Unit switched on.", unit.Inactive ? Say.Warn : Say.Good);
        ModContent.GetInstance<StorageSystem>().Rescan();
    }

    static void Extract(StorageUnitEntity unit)
    {
        if (NetRole.RemoteClient) { UnitNet.Extract(unit); return; }
        if (unit.Store.Used <= 0)
        {
            Say.Text("This Storage Unit is empty.", Say.Warn);
            return;
        }

        int type = StorageCoreBase.TypeForTier(unit.Tier);
        Item item = new Item();
        item.SetDefaults(type, default);
        if (item.ModItem is not StorageCoreBase core) return;

        core.Fill(unit.Store.ToSave(ItemIds.ToId));
        int slots = unit.Store.Used;
        unit.Store = new ItemStore(unit.Capacity, ItemIds.MaxStackOf);

        Main.LocalPlayer.QuickSpawnItem(new EntitySource_TileBreak(unit.Position.X, unit.Position.Y), item);
        SoundEngine.PlaySound(SoundID.Item37);
        Say.Text($"Moved {slots} slots into a {item.Name}. Tap an empty Storage Unit with it to pour them back.", Say.Good);
        ModContent.GetInstance<StorageSystem>().Rescan();
    }

    static void Pour(Item held, StorageCoreBase core, StorageUnitEntity unit)
    {
        if (NetRole.RemoteClient) { UnitNet.Pour(held, core, unit); return; }
        if (core.Slots <= 0)
        {
            Say.Text("This core holds nothing.", Say.Warn);
            return;
        }
        if (unit.Store.Used > 0)
        {
            Say.Text("Pour a core into an empty Storage Unit.", Say.Warn);
            return;
        }
        if (core.Slots > unit.Capacity)
        {
            Say.Text($"This core needs {core.Slots} slots but the unit has {unit.Capacity}. Upgrade the unit first.", Say.Bad);
            return;
        }

        var store = new ItemStore(unit.Capacity, ItemIds.MaxStackOf);
        store.LoadSave(core.Data, ItemIds.FromId);
        unit.Store = store;

        held.stack -= 1;
        if (held.stack <= 0)
        {
            held.SetDefaults(0, default);
            held.stack = 0;
        }
        SoundEngine.PlaySound(SoundID.Item37);
        Say.Text($"Poured {store.Used} slots into the Storage Unit.", Say.Good);
        ModContent.GetInstance<StorageSystem>().Rescan();
    }
}
