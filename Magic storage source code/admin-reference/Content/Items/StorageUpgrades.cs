using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace UnifiedStorage.Content.Items;

public abstract class StorageUpgradeItem : ModItem
{
    public override void SetDefaults() => ItemStats.Apply(Item, 26, 26, 50000, 99, ItemRarityID.LightRed);
}

public class DemoniteStorageUpgrade : StorageUpgradeItem
{
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.DemoniteBar, 10).AddIngredient(ItemID.Amethyst)
        .AddTile(TileID.Anvils).Register();
}

public class CrimtaneStorageUpgrade : StorageUpgradeItem
{
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.CrimtaneBar, 10).AddIngredient(ItemID.Amethyst)
        .AddTile(TileID.Anvils).Register();
}

public class HellstoneStorageUpgrade : StorageUpgradeItem
{
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.HellstoneBar, 10).AddIngredient(ItemID.Topaz)
        .AddTile(TileID.Anvils).Register();
}

public class HallowedStorageUpgrade : StorageUpgradeItem
{
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.HallowedBar, 10)
        .AddIngredient(ItemID.SoulofFright).AddIngredient(ItemID.SoulofMight).AddIngredient(ItemID.SoulofSight)
        .AddIngredient(ItemID.Sapphire)
        .AddTile(TileID.Anvils).Register();
}

public class BlueChlorophyteStorageUpgrade : StorageUpgradeItem
{
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.ShroomiteBar, 5).AddIngredient(ItemID.SpectreBar, 5)
        .AddIngredient(ItemID.BeetleHusk, 2).AddIngredient(ItemID.Emerald)
        .AddTile(TileID.Anvils).Register();
}

public class LuminiteStorageUpgrade : StorageUpgradeItem
{
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.LunarBar, 10)
        .AddIngredient(ItemID.FragmentSolar, 5).AddIngredient(ItemID.FragmentVortex, 5)
        .AddIngredient(ItemID.FragmentNebula, 5).AddIngredient(ItemID.FragmentStardust, 5)
        .AddIngredient(ItemID.Ruby)
        .AddTile(TileID.Anvils).Register();
}

public class TerraStorageUpgrade : StorageUpgradeItem
{
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient<RadiantJewel>(10)
        .AddRecipeGroup(StorageRecipeGroups.DiamondOrShadowDiamond)
        .AddTile(TileID.Anvils).Register();
}
