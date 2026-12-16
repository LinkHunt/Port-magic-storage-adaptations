using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using magicstoragerework.Items;
using Terraria.ObjectData;

namespace magicstoragerework.Tiles;

/// <summary>Shared 2x2 placement layout for non-entity core access/material blocks.</summary>
public abstract class BasicComponentTile : ModTile
{
    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileSolid[Type] = false;
        Main.tileSolidTop[Type] = true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style2x2);
        TileObjectData.newTile.Origin = new Point16(1, 1);
        TileObjectData.newTile.CoordinateHeights = new int[] { 16, 18 };
        TileObjectData.addTile(Type);
        AddMapEntry(new Color(153, 107, 61));
    }
}

public sealed class StorageComponentTile : BasicComponentTile
{
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        RegisterItemDrop(ModContent.ItemType<StorageComponentItem>());
    }

    public override string Texture => "Assets/original/Components/StorageComponent";
}

public sealed class StorageAccessTile : BasicComponentTile
{
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        RegisterItemDrop(ModContent.ItemType<StorageAccessItem>());
    }

    public override string Texture => "Assets/original/Components/StorageAccess";
}

public sealed class CraftingAccessTile : BasicComponentTile
{
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        RegisterItemDrop(ModContent.ItemType<CraftingUnitItem>());
    }

    public override string Texture => "Assets/original/Components/CraftingAccess";
}
