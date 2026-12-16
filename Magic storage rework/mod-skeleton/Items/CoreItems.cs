using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using magicstoragerework.Tiles;

namespace magicstoragerework.Items;

/// <summary>
/// Crafting material only, matching the BunnyLoader admin reference.
/// It is not a placeable tile or a network node.
/// </summary>
public sealed class StorageComponentItem : ModItem
{
    public override string Texture => "Assets/original/Items/StorageComponent";

    public override void SetDefaults()
    {
        Item.width = 24;
        Item.height = 24;
        Item.maxStack = 9999;
        Item.value = 4000;
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddRecipeGroup("Wood", 10)
            .AddRecipeGroup("IronBar", 2)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}

public sealed class StorageHeartItem : CorePlaceableItem
{
    protected override int PlacedTile => ModContent.TileType<StorageHeartTile>();
    protected override int Rarity => ItemRarityID.Blue;
    protected override int Value => Item.sellPrice(gold: 1, silver: 35);
    public override string Texture => "Assets/original/Items/StorageHeart";

    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 3;

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient<StorageComponentItem>()
            .AddRecipeGroup("MagicStorage:AnyDiamond", 2)
            .AddIngredient(ItemID.Emerald, 3)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}

public sealed class StorageAccessItem : CorePlaceableItem
{
    protected override int PlacedTile => ModContent.TileType<StorageAccessTile>();
    protected override int Rarity => ItemRarityID.Blue;
    protected override int Value => Item.sellPrice(silver: 67, copper: 50);
    public override string Texture => "Assets/original/Items/StorageAccess";

    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 5;

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient<StorageComponentItem>()
            .AddRecipeGroup("MagicStorage:AnyDiamond")
            .AddIngredient(ItemID.Topaz, 3)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}

public sealed class CraftingUnitItem : CorePlaceableItem
{
    protected override int PlacedTile => ModContent.TileType<CraftingAccessTile>();
    protected override int Rarity => ItemRarityID.Blue;
    protected override int Value => Item.sellPrice(gold: 1, silver: 16, copper: 25);
    public override string Texture => "Assets/original/Items/CraftingAccess";

    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 10;

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient<StorageComponentItem>()
            .AddRecipeGroup("MagicStorage:AnyDiamond")
            .AddIngredient(ItemID.Sapphire, 3)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}

public sealed class StorageConnectorItem : CorePlaceableItem
{
    protected override int PlacedTile => ModContent.TileType<StorageConnectorTile>();
    protected override int StackLimit => 999;
    protected override int ItemWidth => 12;
    protected override int ItemHeight => 12;
    protected override int Value => Item.sellPrice(copper: 10);
    public override string Texture => "Assets/original/Items/StorageConnector";

    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 100;

    public override void AddRecipes()
    {
        CreateRecipe(16)
            .AddRecipeGroup("Wood", 16)
            .AddRecipeGroup("IronBar")
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}

/// <summary>
/// The single placeable Storage Unit item. Capacity tier belongs to the placed
/// StorageUnitEntity, matching the BunnyLoader admin reference.
/// </summary>
public sealed class StorageUnitItem : CorePlaceableItem
{
    protected override int PlacedTile => ModContent.TileType<StorageUnitTile>();
    protected override int Rarity => ItemRarityID.White;
    protected override int Value => Item.sellPrice(silver: 6);
    public override string Texture => "Assets/original/Items/StorageUnit";

    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 30;

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient<StorageComponentItem>()
            .AddRecipeGroup("MagicStorage:AnyChest")
            .AddRecipeGroup("MagicStorage:AnySilverBar", 10)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}
