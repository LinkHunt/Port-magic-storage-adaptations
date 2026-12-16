using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using magicstoragerework.Components;

namespace magicstoragerework.Storage;

/// <summary>Result of one atomic storage-backed crafting request.</summary>
public sealed class RecipeCraftExecutionResult
{
    public bool Success { get; internal set; }
    public int Crafted { get; internal set; }
    public string Error { get; internal set; }
}

/// <summary>
/// Executes registered recipes against detached snapshots of all connected
/// Storage Units and the player's main inventory. Ingredients are committed
/// before BunnyLoader's normal craft-grant pipeline runs.
/// </summary>
public static class RecipeExecution
{
    private const int MainInventorySlotCount = 50;
    private const int MaximumBatchSize = 999;

    private sealed class UnitSnapshot
    {
        public StorageUnitEntity Unit;
        public long Revision;
        public List<Item> Items = new();
        public bool Changed;
    }

    private readonly struct PlayerSlotFingerprint
    {
        public readonly int Type;
        public readonly int Stack;
        public readonly int Prefix;
        public readonly bool Favorited;
        public readonly bool NewAndShiny;
        public readonly string SavedItemData;

        public PlayerSlotFingerprint(Item item)
        {
            Type = item.type;
            Stack = item.stack;
            Prefix = item.prefix;
            Favorited = item.favorited;
            NewAndShiny = item.newAndShiny;

            // Capture ItemIO's vanilla/ModItem data plus attached GlobalItem
            // SaveData explicitly, including globals on vanilla items.
            SavedItemData = CaptureSavedItemData(item);
        }

        public bool Matches(Item item)
            => item.type == Type
                && item.stack == Stack
                && item.prefix == Prefix
                && item.favorited == Favorited
                && item.newAndShiny == NewAndShiny
                && string.Equals(
                    CaptureSavedItemData(item),
                    SavedItemData,
                    StringComparison.Ordinal);
    }

    private static string CaptureSavedItemData(Item item)
    {
        // ItemIO.Save includes GlobalItem.SaveData only for items with a
        // ModItem instance. Capture attached globals explicitly as well so
        // vanilla items carrying GlobalItem state are covered too.
        var globalData = new TagCompound();
        foreach (GlobalItem global in item.EntityGlobals)
        {
            var saved = new TagCompound();
            global.SaveData(item, saved);
            if (saved.Count > 0)
                globalData[global.FullName] = saved;
        }

        return ItemIO.Save(item).ToString()
            + "|GlobalItems:"
            + globalData.ToString();
    }

    public static RecipeCraftExecutionResult Craft(
        StorageHeartEntity heart,
        Player player,
        Recipe recipe,
        int crafts = 1)
    {
        var result = new RecipeCraftExecutionResult();

        if (heart == null || player.IsNull || recipe.IsNull)
        {
            result.Error = "Missing Heart, player, or recipe.";
            return result;
        }

        if (crafts < 1 || crafts > MaximumBatchSize)
        {
            result.Error = $"Craft count must be between 1 and {MaximumBatchSize}.";
            return result;
        }

        // Commit and grant one craft at a time. A failure in the output
        // pipeline can then affect at most the ingredients for that one
        // result, never the ingredients reserved for the rest of the batch.
        if (crafts > 1)
        {
            for (int craftIndex = 0; craftIndex < crafts; craftIndex++)
            {
                RecipeCraftExecutionResult single = Craft(heart, player, recipe, 1);
                result.Crafted += single.Crafted;
                if (!single.Success)
                {
                    result.Error = $"Batch stopped after {result.Crafted} completed craft(s): "
                        + (single.Error ?? "Craft failed.");
                    return result;
                }
            }

            result.Success = true;
            return result;
        }

        // Re-evaluate stations, environment, and recipe availability immediately
        // before staging. Ingredient counts are recalculated below with callbacks.
        RecipeEvaluation evaluation = RecipeEvaluator.Evaluate(recipe, heart, player);
        if (!evaluation.IsValid || !evaluation.IsEnabled)
        {
            result.Error = evaluation.Error ?? "Recipe is disabled or invalid.";
            return result;
        }
        if (!evaluation.HasCraftingUnit)
        {
            result.Error = "No connected Crafting Unit.";
            return result;
        }
        if (!evaluation.MeetsStationRequirement)
        {
            result.Error = "Required crafting station is missing.";
            return result;
        }
        if (!evaluation.MeetsEnvironmentRequirements)
        {
            result.Error = "Recipe environment or condition is not satisfied.";
            return result;
        }

        StorageNetworkResult network = heart.GetNetwork();
        if (!network.Valid || network.CraftingUnits.Count == 0)
        {
            result.Error = network.Error ?? "Crafting network is unavailable.";
            return result;
        }

        int playerSlotCount = Math.Min(MainInventorySlotCount, player.inventory.Length);
        var playerOriginal = new PlayerSlotFingerprint[playerSlotCount];
        var stagedPlayer = new List<Item>(playerSlotCount);
        var changedPlayerSlots = new bool[playerSlotCount];
        try
        {
            for (int slot = 0; slot < playerSlotCount; slot++)
            {
                Item current = player.inventory[slot];
                playerOriginal[slot] = new PlayerSlotFingerprint(current);

                if (current.IsNull || current.IsAir)
                {
                    stagedPlayer.Add(Item.New());
                    continue;
                }

                Item clone = current.Clone();
                if (clone.IsNull || clone.IsAir)
                    throw new InvalidOperationException("Could not snapshot player inventory.");
                stagedPlayer.Add(clone);
            }
        }
        catch (Exception e)
        {
            result.Error = $"Player inventory snapshot failed: {e.Message}";
            return result;
        }

        var unitSnapshots = new Dictionary<StorageUnitEntity, UnitSnapshot>();
        var stagedResults = new List<Item>(crafts);

        try
        {
            for (int craftIndex = 0; craftIndex < crafts; craftIndex++)
            {
                var requirements = recipe.requiredItemQuickLookup;
                for (int requirementIndex = 0; requirementIndex < requirements.Length; requirementIndex++)
                {
                    Recipe.RequiredItemEntry requirement = requirements[requirementIndex];
                    if (requirement.itemIdOrRecipeGroup == 0)
                        break;

                    int baseAmount = Math.Max(0, requirement.stack);
                    if (baseAmount == 0)
                        continue;

                    int discount = RecipeEvaluator.GetIngredientCraftingDiscount(
                        recipe, requirement, heart, network, player);
                    int amount = Math.Max(0, baseAmount - Math.Clamp(discount, 0, baseAmount));
                    if (amount == 0)
                        continue;

                    if (!TryConsumeRequirement(
                        requirement,
                        amount,
                        network,
                        unitSnapshots,
                        stagedPlayer,
                        changedPlayerSlots))
                    {
                        result.Error = $"Insufficient ingredients for requirement {requirement.itemIdOrRecipeGroup}.";
                        return result;
                    }
                }

                Item output = recipe.createItem.Clone();
                if (output.IsNull || output.IsAir || output.stack <= 0)
                    throw new InvalidOperationException("Recipe output could not be cloned.");

                // Original Magic Storage applies the normal random-prefix
                // roll to each crafted result before invoking OnCraft.
                output.Prefix(-1);
                stagedResults.Add(output);
            }
        }
        catch (Exception e)
        {
            result.Error = $"Craft staging failed: {e.Message}";
            return result;
        }

        // A custom consume callback may have changed inventory while it ran.
        // Reject the plan rather than applying a snapshot based on stale player data.
        try
        {
            for (int slot = 0; slot < playerSlotCount; slot++)
            {
                Item current = player.inventory[slot];
                if (!playerOriginal[slot].Matches(current))
                {
                    result.Error = "Player inventory changed while crafting was being staged.";
                    return result;
                }
            }
        }
        catch (Exception e)
        {
            result.Error = $"Player inventory validation failed: {e.Message}";
            return result;
        }

        var stagedUnitCommits = unitSnapshots.Values
            .Where(snapshot => snapshot.Changed)
            .Select(snapshot => (
                Unit: snapshot.Unit,
                ExpectedRevision: snapshot.Revision,
                Items: snapshot.Items))
            .ToList();

        // One shared Heart transaction validates every participating unit and
        // rejects duplicate/stale entries before swapping any live inventory.
        if (stagedUnitCommits.Count > 0
            && !StorageHeartEntity.TryCommitInventorySnapshots(stagedUnitCommits))
        {
            result.Error = "Storage transaction rejected a stale or invalid inventory snapshot.";
            return result;
        }

        for (int slot = 0; slot < playerSlotCount; slot++)
        {
            if (!changedPlayerSlots[slot])
                continue;

            Item current = player.inventory[slot];
            Item staged = stagedPlayer[slot];
            if (staged.IsNull || staged.IsAir || staged.stack <= 0)
                current.TurnToAir();
            else
                current.stack = staged.stack;
        }

        // This is BunnyLoader's verified craft-grant entry point. It runs
        // Recipe.OnCraft callbacks, ModItem.OnCraft, and ItemLoader.OnCreated,
        // then uses the game's normal inventory/cursor/drop delivery behavior.
        foreach (Item output in stagedResults)
        {
            try
            {
                Main.CraftItem_GrantItem(recipe, output, false);
                result.Crafted++;
            }
            catch (Exception e)
            {
                // Ingredients are already committed. Report partial delivery
                // instead of attempting a dangerous rollback after callbacks.
                result.Error = $"Craft output delivery failed after {result.Crafted} result(s): {e.Message}";
                return result;
            }
        }

        result.Success = true;
        return result;
    }

    private static bool TryConsumeRequirement(
        Recipe.RequiredItemEntry requirement,
        int amount,
        StorageNetworkResult network,
        Dictionary<StorageUnitEntity, UnitSnapshot> unitSnapshots,
        List<Item> playerInventory,
        bool[] changedPlayerSlots)
    {
        int remaining = amount;

        // The admin reference consumes the connected storage pool first.
        foreach (StorageUnitEntity unit in network.Units)
        {
            if (remaining <= 0)
                break;

            if (!unitSnapshots.TryGetValue(unit, out UnitSnapshot snapshot))
            {
                snapshot = CreateSnapshot(unit);
                if (snapshot == null)
                    return false;
                unitSnapshots.Add(unit, snapshot);
            }

            for (int slot = 0; slot < snapshot.Items.Count && remaining > 0; slot++)
            {
                Item stored = snapshot.Items[slot];
                if (stored.IsNull || stored.IsAir || stored.stack <= 0
                    || !requirement.Matches(stored.type))
                    continue;

                int take = Math.Min(remaining, stored.stack);
                stored.stack -= take;
                remaining -= take;
                snapshot.Changed = true;

                if (stored.stack <= 0)
                {
                    snapshot.Items.RemoveAt(slot);
                    slot--;
                }
            }
        }

        // Remaining ingredients are taken from the player's main inventory.
        for (int slot = 0; slot < playerInventory.Count && remaining > 0; slot++)
        {
            Item item = playerInventory[slot];
            if (item.IsNull || item.IsAir || item.stack <= 0
                || !requirement.Matches(item.type))
                continue;

            int take = Math.Min(remaining, item.stack);
            item.stack -= take;
            remaining -= take;
            changedPlayerSlots[slot] = true;

            if (item.stack <= 0)
                playerInventory[slot] = Item.New();
        }

        return remaining == 0;
    }

    private static UnitSnapshot CreateSnapshot(StorageUnitEntity unit)
    {
        long revision = unit.InventoryRevision;
        var snapshot = new UnitSnapshot
        {
            Unit = unit,
            Revision = revision
        };

        try
        {
            foreach (Item stored in unit.Items)
            {
                if (stored.IsNull || stored.IsAir || stored.stack <= 0)
                    return null;

                Item clone = stored.Clone();
                if (clone.IsNull || clone.IsAir)
                    return null;

                snapshot.Items.Add(clone);
            }

            if (unit.InventoryRevision != revision)
                return null;

            return snapshot;
        }
        catch
        {
            return null;
        }
    }
}
