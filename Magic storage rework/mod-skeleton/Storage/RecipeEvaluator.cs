using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using magicstoragerework.Components;
using magicstoragerework.Tiles;

namespace magicstoragerework.Storage;

/// <summary>A single source allocation for one recipe ingredient.</summary>
public sealed class RecipeIngredientAllocation
{
    public StorageUnitEntity StorageUnit { get; }
    public int StorageSlot { get; }
    public int PlayerInventorySlot { get; }
    public long StorageRevision { get; }
    public int ItemType { get; }
    public int Amount { get; }
    public Item ItemSnapshot { get; }
    public bool FromStorage => StorageUnit != null;

    internal RecipeIngredientAllocation(
        StorageUnitEntity unit,
        int storageSlot,
        int playerSlot,
        long storageRevision,
        Item snapshot,
        int amount)
    {
        StorageUnit = unit;
        StorageSlot = storageSlot;
        PlayerInventorySlot = playerSlot;
        StorageRevision = storageRevision;
        ItemSnapshot = snapshot;
        ItemType = snapshot.type;
        Amount = amount;
    }
}

/// <summary>One recipe ingredient requirement that could not be fully supplied.</summary>
public sealed class MissingRecipeIngredient
{
    public int IngredientKey { get; }
    public int Required { get; }
    public int Available { get; }
    public int Missing => Math.Max(0, Required - Available);

    internal MissingRecipeIngredient(int key, int required, int available)
    {
        IngredientKey = key;
        Required = required;
        Available = available;
    }
}

/// <summary>
/// Result of evaluating one registered Terraria recipe against the connected
/// Storage network and the player's main inventory.
/// </summary>
public sealed class RecipeEvaluation
{
    public Recipe Recipe { get; internal set; }
    public int RecipeIndex { get; internal set; }
    public bool IsValid { get; internal set; }
    public bool IsEnabled { get; internal set; }
    public bool HasCraftingUnit { get; internal set; }
    public bool MeetsStationRequirement { get; internal set; }
    public bool MeetsEnvironmentRequirements { get; internal set; }
    public bool HasIngredients { get; internal set; }
    public bool Craftable => IsValid && IsEnabled && HasCraftingUnit
        && MeetsStationRequirement && MeetsEnvironmentRequirements && HasIngredients;
    public int MissingStationTile { get; internal set; } = -1;
    public List<RecipeIngredientAllocation> Allocations { get; } = new();
    public List<MissingRecipeIngredient> MissingIngredients { get; } = new();
    public string Error { get; internal set; }
}

/// <summary>
/// Evaluates the live Terraria recipe table. Recipe groups are matched through
/// BunnyLoader's RequiredItemEntry.Matches rather than placeholder item IDs.
/// Storage is planned first, then the player's main inventory, matching the
/// admin reference's Transfer.Pools order.
/// </summary>
public static class RecipeEvaluator
{
    private const int MainInventorySlotCount = 50;

    public static List<RecipeEvaluation> EvaluateAll(StorageHeartEntity heart, Player player)
    {
        var output = new List<RecipeEvaluation>();
        if (heart == null || player.IsNull)
            return output;

        StorageNetworkResult network = heart.GetNetwork();
        if (!network.Valid)
            return output;

        HashSet<int> stationTiles = BuildSupplementalStationTiles(heart, network);
        int count = Math.Min(Recipe.numRecipes, Main.recipe.Length);
        for (int i = 0; i < count; i++)
        {
            Recipe recipe = Main.recipe[i];
            if (recipe.IsNull || recipe.createItem.IsNull || recipe.createItem.IsAir || recipe.createItem.type <= 0)
                continue;

            output.Add(Evaluate(recipe, i, heart, player, network, stationTiles));
        }

        return output;
    }

    public static RecipeEvaluation Evaluate(
        Recipe recipe,
        StorageHeartEntity heart,
        Player player)
    {
        var invalid = new RecipeEvaluation { Recipe = recipe, IsValid = false };
        if (heart == null || player.IsNull)
        {
            invalid.Error = "Missing Heart or player.";
            return invalid;
        }

        StorageNetworkResult network = heart.GetNetwork();
        if (!network.Valid)
        {
            invalid.Error = network.Error ?? "Storage network is invalid.";
            return invalid;
        }

        HashSet<int> stationTiles = BuildSupplementalStationTiles(heart, network);
        return Evaluate(recipe, FindRecipeIndex(recipe), heart, player, network, stationTiles);
    }

    private static int FindRecipeIndex(Recipe recipe)
    {
        if (recipe.RecipeIndex >= 0)
            return recipe.RecipeIndex;

        int count = Math.Min(Recipe.numRecipes, Main.recipe.Length);
        for (int i = 0; i < count; i++)
            if (Main.recipe[i] == recipe)
                return i;

        return -1;
    }

    private static RecipeEvaluation Evaluate(
        Recipe recipe,
        int recipeIndex,
        StorageHeartEntity heart,
        Player player,
        StorageNetworkResult network,
        HashSet<int> stationTiles)
    {
        var result = new RecipeEvaluation
        {
            Recipe = recipe,
            RecipeIndex = recipeIndex,
            IsValid = !recipe.IsNull && !recipe.createItem.IsNull
                && !recipe.createItem.IsAir && recipe.createItem.type > 0,
            IsEnabled = !recipe.Disabled,
            HasCraftingUnit = network.CraftingUnits.Count > 0,
            MeetsStationRequirement = false,
            MeetsEnvironmentRequirements = false,
            HasIngredients = false
        };

        if (!result.IsValid)
        {
            result.Error = "Recipe has no valid result.";
            return result;
        }

        try
        {
            EvaluateCraftingEnvironment(
                player,
                recipe,
                heart,
                network,
                stationTiles,
                out bool meetsStations,
                out bool meetsEnvironment);

            result.MeetsStationRequirement = meetsStations;
            result.MeetsEnvironmentRequirements = meetsEnvironment;
            if (!meetsStations && recipe.requiredTile >= 0)
                result.MissingStationTile = recipe.requiredTile;

            PlanIngredients(recipe, network, player, result);
            result.HasIngredients = result.MissingIngredients.Count == 0;
        }
        catch (Exception e)
        {
            result.Error = e.Message;
            result.MeetsStationRequirement = false;
            result.MeetsEnvironmentRequirements = false;
            result.HasIngredients = false;
            result.Allocations.Clear();
            result.MissingIngredients.Clear();
        }

        return result;
    }

    private static void EvaluateCraftingEnvironment(
        Player player,
        Recipe recipe,
        StorageHeartEntity heart,
        StorageNetworkResult network,
        HashSet<int> supplementalTiles,
        out bool meetsStations,
        out bool meetsEnvironment)
    {
        bool[] oldAdjTiles = new bool[player.adjTile.Length];
        for (int i = 0; i < oldAdjTiles.Length; i++)
            oldAdjTiles[i] = player.adjTile[i];

        bool oldWater = player.adjWater;
        bool oldLava = player.adjLava;
        bool oldHoney = player.adjHoney;
        bool oldShimmer = player.adjShimmer;
        bool oldAlchemyTable = player.alchemyTable;
        bool oldGraveyard = player.ZoneGraveyard;

        meetsStations = false;
        meetsEnvironment = false;

        try
        {
            foreach (int tile in supplementalTiles)
                if ((uint)tile < (uint)player.adjTile.Length)
                    player.adjTile[tile] = true;

            // Storage-held environment items contribute just as they do in
            // original Magic Storage. Installed stations are included too.
            foreach (Item item in heart.Stations
                         .Concat(network.Units.SelectMany(unit => unit.Items)))
            {
                if (item.IsNull || item.IsAir || item.stack <= 0)
                    continue;

                int tile = item.createTile;
                if (tile >= 0 && tile < TileLoader.TileCount)
                {
                    // BunnyLoader exposes the crafting-specific lava/honey
                    // tile sets. Water and shimmer source sets are not exposed
                    // by the inspected API, so those are not guessed here.
                    if (tile < TileID.Sets.CountsAsLavaForCrafting.Length
                        && TileID.Sets.CountsAsLavaForCrafting[tile])
                        player.adjLava = true;
                    if (tile < TileID.Sets.CountsAsHoneyForCrafting.Length
                        && TileID.Sets.CountsAsHoneyForCrafting[tile])
                        player.adjHoney = true;

                    if (tile == TileID.AlchemyTable)
                        player.alchemyTable = true;
                    if (tile == TileID.Tombstones)
                        player.ZoneGraveyard = true;
                }

                switch (item.type)
                {
                    case ItemID.WaterBucket:
                    case ItemID.BottomlessBucket:
                        player.adjWater = true;
                        break;
                    case ItemID.LavaBucket:
                    case ItemID.BottomlessLavaBucket:
                        player.adjLava = true;
                        break;
                    case ItemID.HoneyBucket:
                    case ItemID.BottomlessHoneyBucket:
                        player.adjHoney = true;
                        break;
                }
            }

            if (heart.Graves.Count >= StorageHeartEntity.RequiredGravestones)
                player.ZoneGraveyard = true;

            // Keep custom RecipeAvailable conditions inside the same temporary
            // station/environment context, matching the admin/original flow.
            meetsStations = Recipe.PlayerMeetsTileRequirements(player, recipe);
            meetsEnvironment = Recipe.PlayerMeetsEnvironmentConditions(player, recipe)
                && RecipeLoader.RecipeAvailable(recipe);
        }
        finally
        {
            for (int i = 0; i < oldAdjTiles.Length; i++)
                player.adjTile[i] = oldAdjTiles[i];

            player.adjWater = oldWater;
            player.adjLava = oldLava;
            player.adjHoney = oldHoney;
            player.adjShimmer = oldShimmer;
            player.alchemyTable = oldAlchemyTable;
            player.ZoneGraveyard = oldGraveyard;
        }
    }

    private static HashSet<int> BuildSupplementalStationTiles(
        StorageHeartEntity heart,
        StorageNetworkResult network)
    {
        var tiles = new HashSet<int>();

        // The admin treats the Crafting Unit itself as an available recipe tile.
        int craftingAccessTile = ModContent.TileType<CraftingAccessTile>();
        if (craftingAccessTile >= 0 && craftingAccessTile < TileLoader.TileCount)
            tiles.Add(craftingAccessTile);

        foreach (Item station in heart.Stations)
            if (!station.IsNull && !station.IsAir)
                AddStationItemTiles(station.type, tiles);

        // The admin reference also counts station items that are simply stored
        // in the connected network; installing them is not required.
        foreach (StorageUnitEntity unit in network.Units)
            foreach (Item stored in unit.Items)
                if (!stored.IsNull && !stored.IsAir && stored.stack > 0)
                    AddStationItemTiles(stored.type, tiles);

        // A complete installed graveyard is both an environment and a
        // tombstone adjacency source for recipes that explicitly require it.
        if (heart.Graves.Count >= StorageHeartEntity.RequiredGravestones)
            tiles.Add(TileID.Tombstones);

        return tiles;
    }

    private static void AddStationItemTiles(int itemType, HashSet<int> tiles)
    {
        if (itemType <= 0)
            return;

        Item sample = new Item(itemType);
        if (sample.IsNull || sample.IsAir)
            return;

        int placedTile = sample.createTile;
        int[] stationItems = TileID.Sets.CraftingStationItemId;

        // Reverse the game's station-item map. This includes vanilla station
        // items and modded placeable station items registered by BunnyLoader.
        int tileLimit = Math.Min(TileLoader.TileCount, stationItems.Length);
        for (int tile = 0; tile < tileLimit; tile++)
            if (stationItems[tile] == itemType)
                tiles.Add(tile);

        if (placedTile < 0 || placedTile >= TileLoader.TileCount)
            return;

        ModTile modTile = TileLoader.GetTile(placedTile);
        bool isStation = placedTile < stationItems.Length
            && stationItems[placedTile] == itemType;

        if (modTile != null && modTile.AdjTiles.Length > 0)
            isStation = true;

        if (!isStation)
            return;

        tiles.Add(placedTile);

        // Preserve vanilla crafting-station equivalences used by the original
        // Magic Storage station analysis.
        switch (placedTile)
        {
            case TileID.GlassKiln:
            case TileID.Hellforge:
                tiles.Add(TileID.Furnaces);
                break;
            case TileID.AdamantiteForge:
                tiles.Add(TileID.Furnaces);
                tiles.Add(TileID.Hellforge);
                break;
            case TileID.MythrilAnvil:
                tiles.Add(TileID.Anvils);
                break;
            case TileID.BewitchingTable:
            case TileID.Tables2:
                tiles.Add(TileID.Tables);
                break;
            case TileID.AlchemyTable:
                tiles.Add(TileID.Bottles);
                tiles.Add(TileID.Tables);
                break;
        }

        if (modTile != null)
            foreach (int adjacentTile in modTile.AdjTiles)
                if (adjacentTile >= 0)
                    tiles.Add(adjacentTile);
    }

    private static bool MeetsEnvironment(
        Player player,
        Recipe recipe,
        StorageHeartEntity heart,
        StorageNetworkResult network)
    {
        bool oldWater = player.adjWater;
        bool oldLava = player.adjLava;
        bool oldHoney = player.adjHoney;
        bool oldShimmer = player.adjShimmer;
        bool oldAlchemyTable = player.alchemyTable;
        bool oldGraveyard = player.ZoneGraveyard;

        try
        {
            // Storage-held environment items contribute just as they do in
            // original Magic Storage. Installed stations are included too.
            foreach (Item item in heart.Stations
                         .Concat(network.Units.SelectMany(unit => unit.Items)))
            {
                if (item.IsNull || item.IsAir || item.stack <= 0)
                    continue;

                int tile = item.createTile;
                if (tile >= 0 && tile < TileLoader.TileCount)
                {
                    // BunnyLoader exposes the crafting-specific lava/honey
                    // tile sets. Water and shimmer source sets are not exposed
                    // by the inspected API, so those are not guessed here.
                    if (tile < TileID.Sets.CountsAsLavaForCrafting.Length
                        && TileID.Sets.CountsAsLavaForCrafting[tile])
                        player.adjLava = true;
                    if (tile < TileID.Sets.CountsAsHoneyForCrafting.Length
                        && TileID.Sets.CountsAsHoneyForCrafting[tile])
                        player.adjHoney = true;

                    if (tile == TileID.AlchemyTable)
                        player.alchemyTable = true;
                    if (tile == TileID.Tombstones)
                        player.ZoneGraveyard = true;
                }

                switch (item.type)
                {
                    case ItemID.WaterBucket:
                    case ItemID.BottomlessBucket:
                        player.adjWater = true;
                        break;
                    case ItemID.LavaBucket:
                    case ItemID.BottomlessLavaBucket:
                        player.adjLava = true;
                        break;
                    case ItemID.HoneyBucket:
                    case ItemID.BottomlessHoneyBucket:
                        player.adjHoney = true;
                        break;
                }
            }

            if (heart.Graves.Count >= StorageHeartEntity.RequiredGravestones)
                player.ZoneGraveyard = true;

            return Recipe.PlayerMeetsEnvironmentConditions(player, recipe)
                && RecipeLoader.RecipeAvailable(recipe);
        }
        finally
        {
            player.adjWater = oldWater;
            player.adjLava = oldLava;
            player.adjHoney = oldHoney;
            player.adjShimmer = oldShimmer;
            player.alchemyTable = oldAlchemyTable;
            player.ZoneGraveyard = oldGraveyard;
        }
    }

    private static void PlanIngredients(
        Recipe recipe,
        StorageNetworkResult network,
        Player player,
        RecipeEvaluation result)
    {
        int[][] storageRemaining = new int[network.Units.Count][];
        long[] storageRevisions = new long[network.Units.Count];

        for (int unitIndex = 0; unitIndex < network.Units.Count; unitIndex++)
        {
            StorageUnitEntity unit = network.Units[unitIndex];
            long revision = unit.InventoryRevision;
            storageRevisions[unitIndex] = revision;

            storageRemaining[unitIndex] = new int[unit.Items.Count];
            for (int slot = 0; slot < unit.Items.Count; slot++)
            {
                Item stored = unit.Items[slot];
                storageRemaining[unitIndex][slot] =
                    stored.IsNull || stored.IsAir ? 0 : Math.Max(0, stored.stack);
            }

            if (unit.InventoryRevision != revision)
                throw new InvalidOperationException("Storage changed while recipe ingredients were being read.");
        }

        int playerSlotCount = Math.Min(MainInventorySlotCount, player.inventory.Length);
        int[] playerRemaining = new int[playerSlotCount];
        for (int slot = 0; slot < playerSlotCount; slot++)
        {
            Item item = player.inventory[slot];
            playerRemaining[slot] = item.IsNull || item.IsAir ? 0 : Math.Max(0, item.stack);
        }

        var requirements = recipe.requiredItemQuickLookup;
        for (int requirementIndex = 0; requirementIndex < requirements.Length; requirementIndex++)
        {
            Recipe.RequiredItemEntry requirement = requirements[requirementIndex];
            if (requirement.itemIdOrRecipeGroup == 0)
                break;

            int needed = Math.Max(0, requirement.stack);
            if (needed == 0)
                continue;

            int originalNeeded = needed;

            // Storage is always consumed before the player's inventory.
            for (int unitIndex = 0; unitIndex < network.Units.Count && needed > 0; unitIndex++)
            {
                StorageUnitEntity unit = network.Units[unitIndex];
                for (int slot = 0; slot < unit.Items.Count && needed > 0; slot++)
                {
                    int available = storageRemaining[unitIndex][slot];
                    if (available <= 0)
                        continue;

                    Item stored = unit.Items[slot];
                    if (stored.IsNull || stored.IsAir || !requirement.Matches(stored.type))
                        continue;

                    int take = Math.Min(needed, available);
                    Item snapshot = stored.Clone();
                    if (snapshot.IsNull || snapshot.IsAir)
                        throw new InvalidOperationException("Could not snapshot a stored crafting ingredient.");

                    snapshot.stack = take;
                    result.Allocations.Add(new RecipeIngredientAllocation(
                        unit, slot, -1, storageRevisions[unitIndex], snapshot, take));

                    storageRemaining[unitIndex][slot] -= take;
                    needed -= take;
                }
            }

            for (int slot = 0; slot < playerSlotCount && needed > 0; slot++)
            {
                int available = playerRemaining[slot];
                if (available <= 0)
                    continue;

                Item inventoryItem = player.inventory[slot];
                if (inventoryItem.IsNull || inventoryItem.IsAir
                    || !requirement.Matches(inventoryItem.type))
                    continue;

                int take = Math.Min(needed, available);
                Item snapshot = inventoryItem.Clone();
                if (snapshot.IsNull || snapshot.IsAir)
                    throw new InvalidOperationException("Could not snapshot a player crafting ingredient.");

                snapshot.stack = take;
                result.Allocations.Add(new RecipeIngredientAllocation(
                    null, -1, slot, 0, snapshot, take));

                playerRemaining[slot] -= take;
                needed -= take;
            }

            if (needed > 0)
                result.MissingIngredients.Add(new MissingRecipeIngredient(
                    requirement.itemIdOrRecipeGroup,
                    originalNeeded,
                    originalNeeded - needed));
        }
    }
}
