using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using magicstoragerework.Storage;

namespace magicstoragerework.Items;

/// <summary>
/// Upgrade items change a Storage Unit's tier without moving or rewriting its
/// contents. StorageUnitTile owns the single-player interaction and consumption.
/// </summary>
public abstract class StorageUpgradeItem : ModItem
{
    public abstract int TargetTier { get; }
    public abstract int TargetStyle { get; }
    protected virtual int UpgradeRarity => ItemRarityID.Blue;
    protected virtual int UpgradeValue => 0;
    public override string Texture => "Assets/original/Items/UpgradeDemonite";

    public override void SetDefaults()
    {
        Item.width = 12;
        Item.height = 12;
        Item.maxStack = 99;
        Item.rare = UpgradeRarity;
        Item.value = UpgradeValue;
    }

    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 10;

    public bool TryApply(StorageUnitEntity unit)
        => unit != null && unit.TryUpgradeTo(TargetTier, TargetStyle);
}

public sealed class DemoniteStorageUpgradeItem : StorageUpgradeItem
{
    public override int TargetTier => StorageTier.DemoniteCrimtane;
    public override int TargetStyle => StorageTier.StyleDemonite;
    protected override int UpgradeValue => Item.sellPrice(silver: 32);
    public override string Texture => "Assets/original/Items/UpgradeDemonite";
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.DemoniteBar, 10).AddIngredient(ItemID.Amethyst)
        .AddTile(TileID.Anvils).Register();
}

public sealed class CrimtaneStorageUpgradeItem : StorageUpgradeItem
{
    public override int TargetTier => StorageTier.DemoniteCrimtane;
    public override int TargetStyle => StorageTier.StyleCrimtane;
    protected override int UpgradeValue => Item.sellPrice(silver: 32);
    public override string Texture => "Assets/original/Items/UpgradeCrimtane";
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.CrimtaneBar, 10).AddIngredient(ItemID.Amethyst)
        .AddTile(TileID.Anvils).Register();
}

public sealed class HellstoneStorageUpgradeItem : StorageUpgradeItem
{
    public override int TargetTier => StorageTier.Hellstone;
    public override int TargetStyle => StorageTier.StyleHellstone;
    protected override int UpgradeRarity => ItemRarityID.Green;
    protected override int UpgradeValue => Item.sellPrice(silver: 40);
    public override string Texture => "Assets/original/Items/UpgradeHellstone";
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.HellstoneBar, 10).AddIngredient(ItemID.Topaz)
        .AddTile(TileID.Anvils).Register();
}

public sealed class HallowedStorageUpgradeItem : StorageUpgradeItem
{
    public override int TargetTier => StorageTier.Hallowed;
    public override int TargetStyle => StorageTier.StyleHallowed;
    protected override int UpgradeRarity => ItemRarityID.LightRed;
    protected override int UpgradeValue => Item.sellPrice(silver: 40);
    public override string Texture => "Assets/original/Items/UpgradeHallowed";
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.HallowedBar, 10)
        .AddIngredient(ItemID.SoulofFright).AddIngredient(ItemID.SoulofMight)
        .AddIngredient(ItemID.SoulofSight).AddIngredient(ItemID.Sapphire)
        .AddTile(TileID.MythrilAnvil).Register();
}

public sealed class BlueChlorophyteStorageUpgradeItem : StorageUpgradeItem
{
    public override int TargetTier => StorageTier.BlueChlorophyte;
    public override int TargetStyle => StorageTier.StyleBlueChlorophyte;
    protected override int UpgradeRarity => ItemRarityID.Lime;
    protected override int UpgradeValue => Item.sellPrice(gold: 1);
    public override string Texture => "Assets/original/Items/UpgradeBlueChlorophyte";
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.ShroomiteBar, 5).AddIngredient(ItemID.SpectreBar, 5)
        .AddIngredient(ItemID.BeetleHusk, 2).AddIngredient(ItemID.Emerald)
        .AddTile(TileID.MythrilAnvil).Register();
}

public sealed class LuminiteStorageUpgradeItem : StorageUpgradeItem
{
    public override int TargetTier => StorageTier.Luminite;
    public override int TargetStyle => StorageTier.StyleLuminite;
    protected override int UpgradeRarity => ItemRarityID.Red;
    protected override int UpgradeValue => Item.sellPrice(gold: 1, silver: 50);
    public override string Texture => "Assets/original/Items/UpgradeLuminite";
    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.LunarBar, 10)
        .AddIngredient(ItemID.FragmentSolar, 5).AddIngredient(ItemID.FragmentVortex, 5)
        .AddIngredient(ItemID.FragmentNebula, 5).AddIngredient(ItemID.FragmentStardust, 5)
        .AddIngredient(ItemID.Ruby)
        .AddTile(TileID.LunarCraftingStation).Register();
}

public sealed class TerraStorageUpgradeItem : StorageUpgradeItem
{
    public override int TargetTier => StorageTier.Terra;
    public override int TargetStyle => StorageTier.StyleTerra;
    protected override int UpgradeRarity => ItemRarityID.Purple;
    protected override int UpgradeValue => Item.sellPrice(gold: 10);
    public override string Texture => "Assets/original/Items/UpgradeTerra";

    // Original recipe requires Magic Storage's Radiant Jewel. It is intentionally
    // not substituted with a vanilla item; add the recipe when that material is ported.
}
