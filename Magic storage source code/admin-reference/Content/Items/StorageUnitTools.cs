using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using UnifiedStorage.Common.Game;
using UnifiedStorage.Common.Storage;

namespace UnifiedStorage.Content.Items;

/// <summary>Hold it and tap a Storage Unit to switch the unit off or on. Switched-off units leave the network.</summary>
public class StorageDeactivator : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 32;
        Item.height = 32;
        Item.maxStack = 1;
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.sellPrice(0, 0, 40, 0);
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.ActuationRod)
        .AddIngredient<StorageComponent>()
        .AddTile(TileID.Anvils)
        .Register();
}

/// <summary>Hold it and tap a Storage Unit to pull every item out into a Storage Core.</summary>
public class StorageExtractor : ModItem
{
    public override void SetDefaults()
    {
        Item.width = 34;
        Item.height = 34;
        Item.maxStack = 1;
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.sellPrice(0, 0, 40, 0);
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.Wrench)
        .AddIngredient<StorageComponent>()
        .AddIngredient(ItemID.Wire, 10)
        .AddRecipeGroup(RecipeGroups.IronBar, 5)
        .AddTile(TileID.Anvils)
        .Register();
}

/// <summary>
/// Holds the contents of one Storage Unit. Tap an empty Storage Unit with it to pour the contents back in.
/// Cores keep their data inside the item, so they cannot be stored in the network.
/// </summary>
public abstract class StorageCoreBase : ModItem
{
    /// <summary>Tier of the unit the core came from (see <see cref="StorageDefs.Tiers"/>).</summary>
    public abstract int Tier { get; }

    /// <summary>Saved stacks. The list is replaced, never edited, so cloned items can share it.</summary>
    public List<TagCompound> Data = new();

    public int Slots => Data?.Count ?? 0;

    public override void SetDefaults()
    {
        Item.width = 16;
        Item.height = 16;
        Item.maxStack = 1;
        Item.value = 0;
        Item.rare = Tier >= 5 ? ItemRarityID.Red : Tier >= 3 ? ItemRarityID.Lime : Tier >= 1 ? ItemRarityID.LightRed : ItemRarityID.Blue;
    }

    public void Fill(List<TagCompound> data) => Data = data ?? new List<TagCompound>();

    public override void SaveData(TagCompound tag) => tag["items"] = Data ?? new List<TagCompound>();

    public override void LoadData(TagCompound tag) => Data = new List<TagCompound>(tag.GetList<TagCompound>("items"));

    public static int TypeForTier(int tier) => tier switch
    {
        0 => ModContent.ItemType<StorageCore>(),
        1 => ModContent.ItemType<StorageCoreDemonite>(),
        2 => ModContent.ItemType<StorageCoreHellstone>(),
        3 => ModContent.ItemType<StorageCoreHallowed>(),
        4 => ModContent.ItemType<StorageCoreBlueChlorophyte>(),
        5 => ModContent.ItemType<StorageCoreLuminite>(),
        _ => ModContent.ItemType<StorageCoreTerra>(),
    };
}

public class StorageCore : StorageCoreBase { public override int Tier => 0; }
public class StorageCoreDemonite : StorageCoreBase { public override int Tier => 1; }
public class StorageCoreCrimtane : StorageCoreBase { public override int Tier => 1; }
public class StorageCoreHellstone : StorageCoreBase { public override int Tier => 2; }
public class StorageCoreHallowed : StorageCoreBase { public override int Tier => 3; }
public class StorageCoreBlueChlorophyte : StorageCoreBase { public override int Tier => 4; }
public class StorageCoreLuminite : StorageCoreBase { public override int Tier => 5; }
public class StorageCoreTerra : StorageCoreBase { public override int Tier => 6; }

/// <summary>Items that carry data of their own and must never be swallowed by the network.</summary>
public static class StorageBlocked
{
    public static int[] Types() => new[]
    {
        ModContent.ItemType<StorageRemote>(),
        ModContent.ItemType<Locator>(),
        ModContent.ItemType<LocatorDisk>(),
        ModContent.ItemType<PortableAccess>(),
        ModContent.ItemType<PortableAccessHM>(),
        ModContent.ItemType<PortableAccessPreHM>(),
        ModContent.ItemType<PortableCraftingAccess>(),
        ModContent.ItemType<PortableCraftingAccessHM>(),
        ModContent.ItemType<PortableCraftingAccessPreHM>(),
        ModContent.ItemType<StorageCore>(),
        ModContent.ItemType<StorageCoreDemonite>(),
        ModContent.ItemType<StorageCoreCrimtane>(),
        ModContent.ItemType<StorageCoreHellstone>(),
        ModContent.ItemType<StorageCoreHallowed>(),
        ModContent.ItemType<StorageCoreBlueChlorophyte>(),
        ModContent.ItemType<StorageCoreLuminite>(),
        ModContent.ItemType<StorageCoreTerra>(),
    };
}
