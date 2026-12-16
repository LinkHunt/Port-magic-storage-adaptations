using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using magicstoragerework.Items;
using magicstoragerework.Storage;
using magicstoragerework.UI;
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
        TileObjectData.newTile.LavaDeath = false;
        TileObjectData.newTile.HookCheckIfCanPlace = new PlacementHook(StoragePlacement.CanPlace, -1, 0, true);
        TileObjectData.newAlternate.CopyFrom(TileObjectData.newTile);
        TileObjectData.newAlternate.AnchorBottom = AnchorData.Empty;
        TileObjectData.addAlternate(0);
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

    public override bool RightClick(int i, int j)
    {
        StorageNetworkResult network = StorageNetwork.Resolve(i, j);
        if (!network.Valid || network.Heart == null)
        {
            Main.NewText($"Storage network unavailable: {network.Error}");
            return false;
        }

        ModContent.GetInstance<StorageAccessUISystem>()
            .Show(network.Heart.Position.X, network.Heart.Position.Y);
        Main.LocalPlayer.tileInteractionHappened = true;
        return true;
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
