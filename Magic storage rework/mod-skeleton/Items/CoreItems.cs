using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using magicstoragerework.Tiles;

namespace magicstoragerework.Items;

public sealed class StorageComponentItem : CorePlaceableItem
{
    protected override int PlacedTile => ModContent.TileType<StorageComponentTile>();
    public override string Texture => "Assets/original/Items/StorageComponent";

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddRecipeGroup(RecipeGroupID.Wood, 10)
            .AddRecipeGroup(RecipeGroupID.IronBar, 2)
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
            .AddRecipeGroup(RecipeGroupID.Wood, 16)
            .AddRecipeGroup(RecipeGroupID.IronBar)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}

public sealed class BasicStorageUnitItem : CorePlaceableItem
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

/// <summary>Tier 1 variants share 80 slots but use distinct original sprite rows.</summary>
public sealed class DemoniteStorageUnitItem : CorePlaceableItem
{
    protected override int PlacedTile => ModContent.TileType<StorageUnitTile>();
    protected override int PlaceStyle => 1;
    protected override int Rarity => ItemRarityID.Blue;
    protected override int Value => Item.sellPrice(silver: 32);
    public override string Texture => "Assets/original/Items/StorageUnitDemonite";
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 10;
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<BasicStorageUnitItem>().AddIngredient<DemoniteStorageUpgradeItem>().Register();
}

public sealed class CrimtaneStorageUnitItem : CorePlaceableItem
{
    protected override int PlacedTile => ModContent.TileType<StorageUnitTile>();
    protected override int PlaceStyle => 2;
    protected override int Rarity => ItemRarityID.Blue;
    protected override int Value => Item.sellPrice(silver: 32);
    public override string Texture => "Assets/original/Items/StorageUnitCrimtane";
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 10;
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<BasicStorageUnitItem>().AddIngredient<CrimtaneStorageUpgradeItem>().Register();
}

public sealed class HellstoneStorageUnitItem : CorePlaceableItem
{
    protected override int PlacedTile => ModContent.TileType<StorageUnitTile>();
    protected override int PlaceStyle => 3;
    protected override int Rarity => ItemRarityID.Green;
    protected override int Value => Item.sellPrice(silver: 50);
    public override string Texture => "Assets/original/Items/StorageUnitHellstone";
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 10;
    public override void AddRecipes()
    {
        CreateRecipe().AddIngredient<DemoniteStorageUnitItem>().AddIngredient<HellstoneStorageUpgradeItem>().Register();
        CreateRecipe().AddIngredient<CrimtaneStorageUnitItem>().AddIngredient<HellstoneStorageUpgradeItem>().Register();
    }
}

public sealed class HallowedStorageUnitItem : CorePlaceableItem
{
    protected override int PlacedTile => ModContent.TileType<StorageUnitTile>();
    protected override int PlaceStyle => 4;
    protected override int Rarity => ItemRarityID.LightRed;
    protected override int Value => Item.sellPrice(gold: 1);
    public override string Texture => "Assets/original/Items/StorageUnitHallowed";
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 10;
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<HellstoneStorageUnitItem>().AddIngredient<HallowedStorageUpgradeItem>().Register();
}

public sealed class BlueChlorophyteStorageUnitItem : CorePlaceableItem
{
    protected override int PlacedTile => ModContent.TileType<StorageUnitTile>();
    protected override int PlaceStyle => 5;
    protected override int Rarity => ItemRarityID.Lime;
    protected override int Value => Item.sellPrice(gold: 1, silver: 60);
    public override string Texture => "Assets/original/Items/StorageUnitBlueChlorophyte";
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 10;
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<HallowedStorageUnitItem>().AddIngredient<BlueChlorophyteStorageUpgradeItem>().Register();
}

public sealed class LuminiteStorageUnitItem : CorePlaceableItem
{
    protected override int PlacedTile => ModContent.TileType<StorageUnitTile>();
    protected override int PlaceStyle => 6;
    protected override int Rarity => ItemRarityID.Red;
    protected override int Value => Item.sellPrice(gold: 2, silver: 50);
    public override string Texture => "Assets/original/Items/StorageUnitLuminite";
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 5;
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<BlueChlorophyteStorageUnitItem>().AddIngredient<LuminiteStorageUpgradeItem>().Register();
}

public sealed class TerraStorageUnitItem : CorePlaceableItem
{
    protected override int PlacedTile => ModContent.TileType<StorageUnitTile>();
    protected override int PlaceStyle => 7;
    protected override int Rarity => ItemRarityID.Purple;
    protected override int Value => Item.sellPrice(silver: 12);
    public override string Texture => "Assets/original/Items/StorageUnitTerra";
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<LuminiteStorageUnitItem>().AddIngredient<TerraStorageUpgradeItem>().Register();
}
