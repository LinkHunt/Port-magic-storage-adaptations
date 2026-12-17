using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using magicstoragerework.Tiles;

namespace magicstoragerework.Storage;

/// <summary>
/// Persistent contents for one Storage Unit. Items are stored as complete ItemIO
/// compounds, not reduced type/prefix/stack records.
/// </summary>
public sealed class StorageUnitEntity : ModTileEntity
{
    private List<Item> items = new();
    // Mirrors admin ItemStore.SetCapacity: loading more saved slots expands the live slot limit.
    private int slotCapacity;

    // Raw ItemIO records that could not be reconstructed are retained across
    // subsequent saves instead of being silently discarded.
    private readonly List<TagCompound> quarantinedItems = new();

    private bool inactive;
    private long inventoryRevision;

    /// <summary>Changes whenever the stored item list is committed or mutated.</summary>
    public long InventoryRevision => inventoryRevision;

    public int Tier { get; private set; } = StorageTier.Basic;
    public bool Inactive
    {
        get => inactive;
        set
        {
            if (inactive == value)
                return;

            inactive = value;
            RefreshTileFrame();
        }
    }
    public int Capacity => StorageTier.GetCapacity(Tier);
    private int SlotCapacity => Math.Max(Capacity, slotCapacity);
    public int UsedSlots => items.Count;
    public bool IsFull => items.Count >= Capacity;
    public bool IsEmpty => items.Count == 0;

    public IReadOnlyList<Item> Items => items;

    public override bool IsTileValidForEntity(int x, int y)
    {
        if (!WorldGen.InWorld(x, y))
            return false;

        Tile tile = Main.tile[x, y];
        return tile.HasTile
            && tile.TileType == ModContent.TileType<StorageUnitTile>()
            && tile.TileFrameX % 36 == 0
            && tile.TileFrameY % 36 == 0;
    }

    /// <summary>
    /// Tops up compatible stacks first, then creates new slots up to capacity.
    /// Returns the amount accepted without mutating the caller's Item.
    /// Compatibility includes BunnyLoader stack hooks and full ItemIO data.
    /// </summary>
    public int Insert(Item source)
    {
        if (source.IsNull || source.IsAir || Inactive)
            return 0;

        // Work against detached Item clones. A custom CanStack/OnStack/Clone hook
        // can throw; no live storage entry is changed until the full operation
        // has completed successfully.
        try
        {
            Item sourceSnapshot = source.Clone();
            if (sourceSnapshot.IsNull || sourceSnapshot.IsAir || sourceSnapshot.stack <= 0)
                return 0;

            List<Item> stagedItems = new(items.Count);
            foreach (Item stored in items)
            {
                if (stored.IsNull || stored.IsAir)
                    return 0;

                Item staged = stored.Clone();
                if (staged.IsNull || staged.IsAir)
                    return 0;

                stagedItems.Add(staged);
            }

            int remaining = sourceSnapshot.stack;
            int accepted = 0;
            int maxStack = Math.Max(1, sourceSnapshot.maxStack);

            // Match original Magic Storage: fill compatible existing stacks first.
            foreach (Item stored in stagedItems)
            {
                if (remaining <= 0)
                    break;
                if (stored.stack >= stored.maxStack)
                    continue;
                if (!StorageItemStacking.CanCombine(stored, sourceSnapshot))
                    continue;

                int transfer = Math.Min(remaining, stored.maxStack - stored.stack);
                if (transfer <= 0)
                    continue;

                // The source snapshot is detached from the caller. infiniteSource
                // leaves its stack unchanged while native BunnyLoader stack hooks run.
                ItemLoader.StackItems(
                    stored,
                    sourceSnapshot,
                    out int transferred,
                    infiniteSource: true,
                    numToTransfer: transfer);

                if (transferred <= 0)
                    continue;

                if (sourceSnapshot.favorited)
                    stored.favorited = true;
                if (sourceSnapshot.newAndShiny)
                    stored.newAndShiny = true;

                remaining -= transferred;
                accepted += transferred;
            }

            while (remaining > 0 && stagedItems.Count < SlotCapacity)
            {
                int transfer = Math.Min(remaining, maxStack);
                Item stored = sourceSnapshot.Clone();
                if (stored.IsNull || stored.IsAir)
                    throw new InvalidOperationException("Failed to clone source item for storage.");

                stored.stack = transfer;
                stagedItems.Add(stored);

                remaining -= transfer;
                accepted += transfer;
            }

            if (accepted <= 0)
                return 0;

            // Single reference swap: the live inventory is untouched until now.
            items = stagedItems;
            inventoryRevision++;

            // Framing is cosmetic. A frame failure must not make the caller believe
            // that a committed inventory transfer failed and retry the same items.
            try
            {
                RefreshTileFrame();
            }
            catch
            {
                // Inventory commit remains authoritative; next entity update can reframe.
            }

            return accepted;
        }
        catch
        {
            // Staging failed. Since no live entry was mutated, report zero accepted.
            return 0;
        }
    }

    /// <summary>Returns a copy of a slot and removes up to amount from that slot.</summary>
    public Item WithdrawSlot(int slot, int amount)
    {
        if (Inactive || slot < 0 || slot >= items.Count || amount <= 0 || items[slot].IsNull || items[slot].IsAir)
            return Item.New();

        Item stored = items[slot];
        int taken = Math.Min(amount, stored.stack);
        Item result = stored.Clone();
        if (result.IsNull || result.IsAir)
            return Item.New();

        result.stack = taken;

        stored.stack -= taken;
        if (stored.stack <= 0)
            items.RemoveAt(slot);

        inventoryRevision++;

        // The item has already been detached from storage. Tile framing is
        // cosmetic and must never prevent the caller from receiving the result.
        try
        {
            RefreshTileFrame();
        }
        catch
        {
            // Inventory state is authoritative; framing can be repaired later.
        }

        return result;
    }

    /// <summary>
    /// Commits a complete detached inventory snapshot prepared by a Heart-level
    /// multi-unit transaction. The caller must finish all fallible staging first.
    /// </summary>
    internal bool CanCommitInventorySnapshot(long expectedRevision)
        => inventoryRevision == expectedRevision;

    internal bool CommitInventorySnapshot(long expectedRevision, List<Item> snapshot)
    {
        if (snapshot == null || inventoryRevision != expectedRevision)
            return false;

        items = snapshot;
        inventoryRevision++;
        try
        {
            RefreshTileFrame();
        }
        catch
        {
            // Inventory state is authoritative; framing can be repaired on Update.
        }

        return true;
    }

    /// <summary>
    /// Changes the tier on the existing entity. The stored Item list is never
    /// replaced or serialized during the upgrade; only capacity and tile framing change.
    /// </summary>
    public bool TryUpgradeTo(int targetTier)
    {
        if (!StorageTier.CanUpgradeTo(Tier, targetTier))
            return false;

        int previousTier = Tier;
        int previousSlotCapacity = slotCapacity;
        Tier = targetTier;
        slotCapacity = Math.Max(StorageTier.GetCapacity(Tier), items.Count);

        bool applied = false;
        try
        {
            applied = StorageUnitFraming.Apply(this);
        }
        catch
        {
            // A cosmetic frame failure must not leave the entity at a tier
            // whose visual state was not successfully applied.
        }

        if (applied)
            return true;

        Tier = previousTier;
        slotCapacity = previousSlotCapacity;
        try
        {
            StorageUnitFraming.Apply(this);
        }
        catch
        {
            // Keep the authoritative tier even if visual repair also fails.
        }

        return false;
    }

    public void RefreshTileFrame() => StorageUnitFraming.Apply(this);

    public override void SaveData(TagCompound tag)
    {
        tag["schema"] = 2;
        tag["tier"] = Tier;
        tag["inactive"] = Inactive;
        tag["items"] = items.Select(ItemIO.Save).ToList();
        tag["recovery_items"] = quarantinedItems.ToList();
    }

    public override void LoadData(TagCompound tag)
    {
        Tier = StorageTier.Clamp(tag.ContainsKey("tier") ? tag.GetInt("tier") : StorageTier.Basic);
        // Older MSR saves may contain a style field; tier remains authoritative.
        inactive = tag.ContainsKey("inactive") && tag.GetBool("inactive");
        items.Clear();
        slotCapacity = Capacity;
        quarantinedItems.Clear();
        inventoryRevision++;

        // Carry forward previously quarantined raw records before reading the
        // active inventory. A failed item reconstruction must survive another save.
        if (tag.ContainsKey("recovery_items"))
        {
            try
            {
                foreach (TagCompound savedItem in tag.GetList<TagCompound>("recovery_items"))
                    quarantinedItems.Add(savedItem);
            }
            catch
            {
                // The recovery container itself is malformed; active item loading
                // still proceeds and the malformed container cannot be reconstructed.
            }
        }

        if (tag.ContainsKey("items"))
        {
            try
            {
                foreach (TagCompound savedItem in tag.GetList<TagCompound>("items"))
                {
                    try
                    {
                        Item item = ItemIO.Load(savedItem);
                        if (item.IsNull || item.IsAir || item.stack <= 0)
                        {
                            quarantinedItems.Add(savedItem);
                            continue;
                        }

                        // Over-capacity inventories are retained intact. They are
                        // not truncated to the current tier's slot limit.
                        items.Add(item);
                    }
                    catch (Exception)
                    {
                        // Keep the original ItemIO compound for a later compatible
                        // loader/mod version instead of silently losing the record.
                        quarantinedItems.Add(savedItem);
                    }
                }
            }
            catch
            {
                // A malformed list container cannot be safely enumerated. Do not
                // clear already restored items or invent replacement item data.
            }
        }

        slotCapacity = Math.Max(Capacity, items.Count);

        try
        {
            RefreshTileFrame();
        }
        catch
        {
            // Loading persistent item data must not fail because a cosmetic
            // tile-frame repair cannot run at this lifecycle point.
        }
    }
}
