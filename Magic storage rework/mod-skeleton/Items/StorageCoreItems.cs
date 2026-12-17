using System;
using System.Collections.Generic;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using magicstoragerework.Storage;

namespace magicstoragerework.Items;

/// <summary>
/// A portable snapshot of one Storage Unit. The tier and complete ItemIO records
/// travel together, so modded item data is not reduced to type/stack pairs.
/// </summary>
public abstract class StorageCoreBase : ModItem
{
    public abstract int Tier { get; }
    public List<TagCompound> Data { get; private set; } = new();
    public int Slots => Data?.Count ?? 0;

    public override void SetDefaults()
    {
        Item.width = 16;
        Item.height = 16;
        Item.maxStack = 1;
        Item.rare = Tier >= StorageTier.Terra ? ItemRarityID.Red
            : Tier >= StorageTier.Hallowed ? ItemRarityID.Lime
            : Tier >= StorageTier.DemoniteCrimtane ? ItemRarityID.LightRed
            : ItemRarityID.Blue;
        Item.value = 0;
    }

    public void Fill(List<TagCompound> data)
        => Data = data == null ? new List<TagCompound>() : new List<TagCompound>(data);

    public override void SaveData(TagCompound tag)
        => tag["items"] = Data ?? new List<TagCompound>();

    public override void LoadData(TagCompound tag)
    {
        Data = new List<TagCompound>();
        if (!tag.ContainsKey("items"))
            return;

        try
        {
            foreach (TagCompound entry in tag.GetList<TagCompound>("items"))
                Data.Add(entry);
        }
        catch
        {
            // A malformed core remains empty rather than inventing item records.
        }
    }

    public static int TypeForTier(int tier) => tier switch
    {
        StorageTier.Basic => ModContent.ItemType<StorageCore>(),
        StorageTier.DemoniteCrimtane => ModContent.ItemType<StorageCoreDemonite>(),
        StorageTier.Hellstone => ModContent.ItemType<StorageCoreHellstone>(),
        StorageTier.Hallowed => ModContent.ItemType<StorageCoreHallowed>(),
        StorageTier.BlueChlorophyte => ModContent.ItemType<StorageCoreBlueChlorophyte>(),
        StorageTier.Luminite => ModContent.ItemType<StorageCoreLuminite>(),
        StorageTier.Terra => ModContent.ItemType<StorageCoreTerra>(),
        _ => ModContent.ItemType<StorageCore>()
    };
}

public sealed class StorageCore : StorageCoreBase { public override string Texture => "Assets/original/Items/StorageCore"; public override int Tier => StorageTier.Basic; }
public sealed class StorageCoreDemonite : StorageCoreBase { public override string Texture => "Assets/original/Items/StorageCoreDemonite"; public override int Tier => StorageTier.DemoniteCrimtane; }
public sealed class StorageCoreHellstone : StorageCoreBase { public override string Texture => "Assets/original/Items/StorageCoreHellstone"; public override int Tier => StorageTier.Hellstone; }
public sealed class StorageCoreHallowed : StorageCoreBase { public override string Texture => "Assets/original/Items/StorageCoreHallowed"; public override int Tier => StorageTier.Hallowed; }
public sealed class StorageCoreBlueChlorophyte : StorageCoreBase { public override string Texture => "Assets/original/Items/StorageCoreBlueChlorophyte"; public override int Tier => StorageTier.BlueChlorophyte; }
public sealed class StorageCoreLuminite : StorageCoreBase { public override string Texture => "Assets/original/Items/StorageCoreLuminite"; public override int Tier => StorageTier.Luminite; }
public sealed class StorageCoreTerra : StorageCoreBase { public override string Texture => "Assets/original/Items/StorageCoreTerra"; public override int Tier => StorageTier.Terra; }

/// <summary>Hold this item and tap a Storage Unit to switch it off or back on.</summary>
public sealed class StorageDeactivatorItem : ModItem
{
    public override string Texture => "Assets/original/Items/StorageDeactivator";

    public override void SetDefaults()
    {
        Item.width = 48;
        Item.height = 48;
        Item.maxStack = 1;
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.sellPrice(silver: 40);
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.ActuationRod)
        .AddIngredient<StorageComponentItem>()
        .AddTile(TileID.Anvils)
        .Register();
}

/// <summary>Hold this item and tap a Storage Unit to move its contents into a Core.</summary>
public sealed class StorageExtractorItem : ModItem
{
    public override string Texture => "Assets/original/Items/StorageCore"; // Temporary visual fallback: no extractor sprite exists in the imported asset set.

    public override void SetDefaults()
    {
        Item.width = 34;
        Item.height = 34;
        Item.maxStack = 1;
        Item.rare = ItemRarityID.Blue;
        Item.value = Item.sellPrice(silver: 40);
    }

    public override void AddRecipes() => CreateRecipe()
        .AddIngredient(ItemID.Wrench)
        .AddIngredient<StorageComponentItem>()
        .AddIngredient(ItemID.Wire, 10)
        .AddRecipeGroup("IronBar", 5)
        .AddTile(TileID.Anvils)
        .Register();
}

/// <summary>
/// Implements the admin UnitTools Deactivator/Extract/Pour interactions for
/// the single-player BunnyLoader target. Network packet handling is outside this
/// target's supported feature set. </summary>
public static class StorageUnitTools
{
    public static bool TryUse(Item held, StorageUnitEntity unit, int tileX, int tileY)
    {
        if (held == null || held.IsNull || held.IsAir || unit == null)
            return false;

        if (held.ModItem is StorageDeactivatorItem)
            Toggle(unit);
        else if (held.ModItem is StorageExtractorItem)
            Extract(held, unit, tileX, tileY);
        else if (held.ModItem is StorageCoreBase core)
            Pour(held, core, unit);
        else
            return false;

        return true;
    }

    private static void Toggle(StorageUnitEntity unit)
    {
        // Inactive's setter updates all four tile frames. StorageNetwork.Resolve
        // is live, so the next Heart operation immediately excludes/includes it.
        unit.Inactive = !unit.Inactive;
        SoundEngine.PlaySound(SoundID.Mech);
        Main.NewText(unit.Inactive
            ? "Storage Unit switched off. Its items are left out of the network."
            : "Storage Unit switched on.");
    }

    private static void Extract(Item held, StorageUnitEntity unit, int tileX, int tileY)
    {
        if (unit.IsEmpty)
        {
            Main.NewText("This Storage Unit is empty.");
            return;
        }

        // Never extract only the visible subset: unresolved ItemIO records must
        // remain in the original unit until a compatible loader can restore them.
        if (unit.UsedSlots != unit.Items.Count)
        {
            Main.NewText("Extraction blocked: this unit contains unresolved recovery records.");
            return;
        }

        long revision = unit.InventoryRevision;
        var data = new List<TagCompound>(unit.Items.Count);
        var backup = new List<Item>(unit.Items.Count);
        try
        {
            foreach (Item stored in unit.Items)
            {
                if (stored == null || stored.IsNull || stored.IsAir || stored.stack <= 0)
                    throw new InvalidOperationException("Storage contains an invalid item.");

                Item backupItem = stored.Clone();
                if (backupItem == null || backupItem.IsNull || backupItem.IsAir)
                    throw new InvalidOperationException("Could not stage a rollback copy.");

                backup.Add(backupItem);
                data.Add(ItemIO.Save(stored));
            }
        }
        catch
        {
            Main.NewText("Could not serialize this Storage Unit. Nothing was changed.");
            return;
        }

        Item coreItem = new();
        coreItem.SetDefaults(StorageCoreBase.TypeForTier(unit.Tier), default);
        if (coreItem.ModItem is not StorageCoreBase core)
            return;

        core.Fill(data);

        // Clear only after the complete Core payload has been staged. If delivery
        // throws, restore the detached backup before returning to the player.
        if (!unit.CommitInventorySnapshot(revision, new List<Item>()))
        {
            Main.NewText("Storage Unit changed during extraction. Nothing was extracted.");
            return;
        }

        try
        {
            Main.LocalPlayer.QuickSpawnItem(new EntitySource_TileBreak(tileX, tileY), coreItem);
        }
        catch
        {
            unit.CommitInventorySnapshot(unit.InventoryRevision, backup);
            Main.NewText("Could not create the Storage Core. The original contents were restored.");
            return;
        }

        SoundEngine.PlaySound(SoundID.Item37);
        Main.NewText($"Moved {data.Count} slots into {coreItem.Name}. Tap an empty unit with it to pour the contents back.");
    }

    private static void Pour(Item held, StorageCoreBase core, StorageUnitEntity unit)
    {
        if (core.Slots <= 0)
        {
            Main.NewText("This Storage Core is empty.");
            return;
        }

        if (!unit.IsEmpty)
        {
            Main.NewText("Pour a Storage Core into an empty Storage Unit.");
            return;
        }

        if (core.Tier != unit.Tier)
        {
            Main.NewText($"This Core requires a {StorageTier.GetName(core.Tier)} Storage Unit.");
            return;
        }

        if (core.Slots > unit.Capacity)
        {
            Main.NewText($"This Core needs {core.Slots} slots but this unit has {unit.Capacity}. Upgrade the unit first.");
            return;
        }

        long revision = unit.InventoryRevision;
        var staged = new List<Item>(core.Slots);
        try
        {
            foreach (TagCompound saved in core.Data)
            {
                Item restored = ItemIO.Load(saved);
                if (restored == null || restored.IsNull || restored.IsAir || restored.stack <= 0)
                    throw new InvalidOperationException("A Core record could not be restored.");

                staged.Add(restored);
            }
        }
        catch
        {
            Main.NewText("This Core contains an item that cannot currently be restored. The Core was kept.");
            return;
        }

        if (staged.Count != core.Slots || !unit.CommitInventorySnapshot(revision, staged))
        {
            Main.NewText("Could not restore this Core into the unit. The Core was kept.");
            return;
        }

        held.stack--;
        if (held.stack <= 0)
            held.TurnToAir();

        SoundEngine.PlaySound(SoundID.Item37);
        Main.NewText($"Restored {staged.Count} slots from the Storage Core.");
    }
}
