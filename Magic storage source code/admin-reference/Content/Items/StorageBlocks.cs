using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using UnifiedStorage.Content.Tiles;

namespace UnifiedStorage.Content.Items;

internal static class ItemStats
{
    public static void Apply(Item item, int w, int h, int value, int maxStack = 99, int rare = ItemRarityID.Green)
    {
        item.width = w;
        item.height = h;
        item.value = value;
        item.maxStack = maxStack;
        item.rare = rare;
    }
}

public class StorageComponent : ModItem
{
    public override void SetDefaults() => ItemStats.Apply(Item, 24, 24, 4000, 9999);

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddRecipeGroup(RecipeGroups.Wood, 10)
            .AddRecipeGroup(RecipeGroups.IronBar, 2)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}

public class StorageUnit : ModItem
{
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<StorageUnitTile>());
        ItemStats.Apply(Item, 28, 28, 20000);
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient<StorageComponent>()
            .AddIngredient(ItemID.Chest)
            .AddRecipeGroup(StorageRecipeGroups.SilverOrTungsten, 10)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}

public class StorageHeart : ModItem
{
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<StorageHeartTile>());
        ItemStats.Apply(Item, 28, 28, 30000);
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient<StorageComponent>()
            .AddRecipeGroup(StorageRecipeGroups.DiamondOrShadowDiamond, 2)
            .AddIngredient(ItemID.Emerald, 3)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}

public class StorageConnector : ModItem
{
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<StorageConnectorTile>());
        ItemStats.Apply(Item, 16, 16, 500, 999);
    }

    public override void AddRecipes()
    {
        CreateRecipe(16)
            .AddRecipeGroup(RecipeGroups.Wood, 16)
            .AddRecipeGroup(RecipeGroups.IronBar, 1)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}

public class StorageAccess : ModItem
{
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<StorageAccessTile>());
        ItemStats.Apply(Item, 28, 28, 15000);
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient<StorageComponent>()
            .AddRecipeGroup(StorageRecipeGroups.DiamondOrShadowDiamond, 1)
            .AddIngredient(ItemID.Topaz, 3)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}

public class StorageCraftingInterface : ModItem
{
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<StorageCraftingTile>());
        ItemStats.Apply(Item, 28, 28, 15000);
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient<StorageComponent>()
            .AddRecipeGroup(StorageRecipeGroups.DiamondOrShadowDiamond, 1)
            .AddIngredient(ItemID.Sapphire, 3)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}

public class RemoteAccess : ModItem
{
    public override void SetDefaults()
    {
        Item.DefaultToPlaceableTile(ModContent.TileType<RemoteAccessTile>());
        ItemStats.Apply(Item, 28, 28, 15000);
    }

    public override void AddRecipes()
    {
        CreateRecipe()
            .AddIngredient<StorageComponent>()
            .AddRecipeGroup(StorageRecipeGroups.DiamondOrShadowDiamond, 3)
            .AddIngredient(ItemID.Ruby, 3)
            .AddTile(TileID.WorkBenches)
            .Register();
    }
}
