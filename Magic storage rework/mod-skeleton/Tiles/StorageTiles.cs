using Microsoft.Xna.Framework;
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
        TileObjectData.newTile.CoordinateHeights = new int[] { 16, 18 };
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
        TileObjectData.newTile.CoordinateHeights = new int[] { 16, 18 };
        // Six horizontal frames encode empty/partial/full × active/inactive.
        // Item placeStyle selects the tier row (0 Basic .. 7 Terra).
        TileObjectData.newTile.StyleHorizontal = true;
        TileObjectData.newTile.StyleMultiplier = 6;
        TileObjectData.newTile.StyleWrapLimit = 6;
        TileObjectData.newTile.HookPostPlaceMyPlayer =
            ModContent.GetInstance<StorageUnitEntity>().Generic_HookPostPlaceMyPlayer;
        TileObjectData.addTile(Type);
        RegisterItemDrop(ModContent.ItemType<BasicStorageUnitItem>());
        AddMapEntry(new Color(115, 125, 165));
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
