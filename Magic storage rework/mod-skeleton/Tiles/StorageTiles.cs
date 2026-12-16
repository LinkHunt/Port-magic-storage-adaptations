using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ObjectData;
using magicstoragerework.Components;
using magicstoragerework.Items;
using magicstoragerework.Storage;

namespace magicstoragerework.Tiles;

public sealed class StorageHeartTile : ModTile
{
    public override string Texture => "Assets/original/Components/StorageHeart";
    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileSolid[Type] = false;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
        TileObjectData.newTile.Origin = new Point16(1, 1);
        TileObjectData.newTile.CoordinateHeights = new int[] { 16, 18 };
        TileObjectData.newTile.LavaDeath = false;
        TileObjectData.newTile.HookCheckIfCanPlace = new PlacementHook(StoragePlacement.CanPlace, -1, 0, true);
        TileObjectData.newAlternate.CopyFrom(TileObjectData.newTile);
        TileObjectData.newAlternate.AnchorBottom = AnchorData.Empty;
        TileObjectData.addAlternate(0);
        TileObjectData.newTile.HookPostPlaceMyPlayer =
            ModContent.GetInstance<StorageHeartEntity>().Generic_HookPostPlaceMyPlayer;
        TileObjectData.addTile(Type);
        RegisterItemDrop(ModContent.ItemType<StorageHeartItem>());
        AddMapEntry(new Color(190, 65, 80));
    }

    public override void KillMultiTile(int i, int j, int frameX, int frameY)
        => ModContent.GetInstance<StorageHeartEntity>().Kill(i, j);
}

public sealed class StorageUnitTile : ModTile
{
    public override string Texture => "Assets/original/Components/StorageUnit";
    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileSolid[Type] = false;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
        TileObjectData.newTile.Origin = new Point16(1, 1);
        TileObjectData.newTile.CoordinateHeights = new int[] { 16, 18 };
        TileObjectData.newTile.LavaDeath = false;
        TileObjectData.newTile.HookCheckIfCanPlace = new PlacementHook(StoragePlacement.CanPlace, -1, 0, true);
        TileObjectData.newAlternate.CopyFrom(TileObjectData.newTile);
        TileObjectData.newAlternate.AnchorBottom = AnchorData.Empty;
        TileObjectData.addAlternate(0);
        // Six horizontal frames encode empty/partial/full × active/inactive.
        // Item placeStyle selects the tier row (0 Basic .. 7 Terra).
        TileObjectData.newTile.StyleHorizontal = true;
        TileObjectData.newTile.StyleMultiplier = 6;
        TileObjectData.newTile.StyleWrapLimit = 6;
        TileObjectData.newTile.HookPostPlaceMyPlayer =
            ModContent.GetInstance<StorageUnitEntity>().Generic_HookPostPlaceMyPlayer;
        TileObjectData.addTile(Type);
        RegisterItemDrop(ModContent.ItemType<BasicStorageUnitItem>(), 0);
        RegisterItemDrop(ModContent.ItemType<DemoniteStorageUnitItem>(), 1);
        RegisterItemDrop(ModContent.ItemType<CrimtaneStorageUnitItem>(), 2);
        RegisterItemDrop(ModContent.ItemType<HellstoneStorageUnitItem>(), 3);
        RegisterItemDrop(ModContent.ItemType<HallowedStorageUnitItem>(), 4);
        RegisterItemDrop(ModContent.ItemType<BlueChlorophyteStorageUnitItem>(), 5);
        RegisterItemDrop(ModContent.ItemType<LuminiteStorageUnitItem>(), 6);
        RegisterItemDrop(ModContent.ItemType<TerraStorageUnitItem>(), 7);
        AddMapEntry(new Color(115, 125, 165));
    }

    /// <summary>
    /// Admin-reference interaction: hold a matching Upgrade Item and right-click/tap
    /// a connected Storage Unit. The entity and its complete ItemIO inventory remain
    /// in place; only tier/style metadata and capacity change.
    /// </summary>
    public override bool RightClick(int i, int j)
    {
        Point16 topLeft = TileObjectData.TopLeft(i, j);
        if (!TileEntity.TryGet(topLeft.X, topLeft.Y, out StorageUnitEntity unit))
            return true;

        Item held = Main.LocalPlayer.HeldItem;
        if (!TryGetUpgradeTarget(held.type, out int targetTier, out int targetStyle))
        {
            Main.NewText($"Storage Unit: {unit.UsedSlots}/{unit.Capacity} slots. Hold a matching Storage Upgrade and tap to upgrade.");
            return true;
        }

        // Require a valid Heart network. Inactive units are still discoverable by the scan.
        StorageNetworkResult network = StorageNetwork.Resolve(i, j);
        if (!network.Valid || network.Heart == null)
        {
            Main.NewText("Connect this Storage Unit to a Storage Heart before upgrading.");
            return true;
        }

        if (!StorageTier.CanUpgradeTo(unit.Tier, targetTier)
            || !StorageTier.IsStyleForTier(targetTier, targetStyle))
        {
            Main.NewText("That Storage Upgrade does not match this Storage Unit's current tier.");
            return true;
        }

        // Change the existing TileEntity in place. Its stored Item list is untouched.
        if (!unit.TryUpgradeTo(targetTier, targetStyle))
        {
            Main.NewText("Storage Unit upgrade failed. No item was consumed.");
            return true;
        }

        held.stack -= 1;
        if (held.stack <= 0)
        {
            held.SetDefaults(0, default);
            held.stack = 0;
        }

        SoundEngine.PlaySound(SoundID.Item37);
        Main.NewText($"Storage Unit upgraded: {unit.UsedSlots}/{unit.Capacity} slots. Stored items preserved.");
        return true;
    }

    private static bool TryGetUpgradeTarget(int itemType, out int targetTier, out int targetStyle)
    {
        if (itemType == ModContent.ItemType<DemoniteStorageUpgradeItem>())
        { targetTier = StorageTier.DemoniteCrimtane; targetStyle = StorageTier.StyleDemonite; return true; }
        if (itemType == ModContent.ItemType<CrimtaneStorageUpgradeItem>())
        { targetTier = StorageTier.DemoniteCrimtane; targetStyle = StorageTier.StyleCrimtane; return true; }
        if (itemType == ModContent.ItemType<HellstoneStorageUpgradeItem>())
        { targetTier = StorageTier.Hellstone; targetStyle = StorageTier.StyleHellstone; return true; }
        if (itemType == ModContent.ItemType<HallowedStorageUpgradeItem>())
        { targetTier = StorageTier.Hallowed; targetStyle = StorageTier.StyleHallowed; return true; }
        if (itemType == ModContent.ItemType<BlueChlorophyteStorageUpgradeItem>())
        { targetTier = StorageTier.BlueChlorophyte; targetStyle = StorageTier.StyleBlueChlorophyte; return true; }
        if (itemType == ModContent.ItemType<LuminiteStorageUpgradeItem>())
        { targetTier = StorageTier.Luminite; targetStyle = StorageTier.StyleLuminite; return true; }
        if (itemType == ModContent.ItemType<TerraStorageUpgradeItem>())
        { targetTier = StorageTier.Terra; targetStyle = StorageTier.StyleTerra; return true; }

        targetTier = -1;
        targetStyle = -1;
        return false;
    }

    public override bool CanKillTile(int i, int j, ref bool blockDamaged)
    {
        if (!WorldGen.InWorld(i, j))
            return true;

        // TileEntity positions are stored at the 2x2 object's top-left.
        // CanKillTile receives the exact clicked cell, which may be any corner.
        Tile clicked = Main.tile[i, j];
        int entityX = i - (clicked.TileFrameX % 36 == 18 ? 1 : 0);
        int entityY = j - (clicked.TileFrameY % 36 == 18 ? 1 : 0);

        if (TileEntity.TryGet(entityX, entityY, out StorageUnitEntity unit) && !unit.IsEmpty)
            return false;

        return true;
    }

    public override void KillMultiTile(int i, int j, int frameX, int frameY)
        => ModContent.GetInstance<StorageUnitEntity>().Kill(i, j);
}

public sealed class StorageConnectorTile : ModTile
{
    public override string Texture => "Assets/original/Components/StorageConnector";
    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileSolid[Type] = false;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style1x1);
        TileObjectData.newTile.HookCheckIfCanPlace = new PlacementHook(StoragePlacement.CanPlace, -1, 0, true);
        TileObjectData.addTile(Type);
        RegisterItemDrop(ModContent.ItemType<StorageConnectorItem>());
        AddMapEntry(new Color(145, 145, 155));
    }
}
