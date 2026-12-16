using Microsoft.Xna.Framework.Graphics;
using Terraria;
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

    public override bool RightClick(int i, int j)
    {
        Tile clicked = Main.tile[i, j];
        if (clicked.TileFrameX % 36 == 18)
            i--;
        if (clicked.TileFrameY % 36 == 18)
            j--;

        if (!TileEntity.TryGet(i, j, out StorageUnitEntity unit))
            return false;

        Player player = Main.LocalPlayer;
        if (player.HeldItem.ModItem is not StorageUpgradeItem upgrade || !upgrade.TryApply(unit))
            return false;

        Item held = player.HeldItem;
        held.stack--;
        if (held.stack <= 0)
            held.TurnToAir();

        if (player.selectedItem == 58)
            Main.mouseItem = held.Clone();

        player.tileInteractionHappened = true;
        unit.RefreshTileFrame();
        return true;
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
        TileObjectData.addTile(Type);
        RegisterItemDrop(ModContent.ItemType<StorageConnectorItem>());
        AddMapEntry(new Color(145, 145, 155));
    }
}
