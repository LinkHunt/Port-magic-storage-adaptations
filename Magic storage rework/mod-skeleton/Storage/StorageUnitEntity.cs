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
    public int EffectiveCapacity => SlotCapacity;
    public int UsedSlots => items.Count + quarantinedItems.Count;
    public bool IsFull => UsedSlots >= SlotCapacity;
    public bool IsEmpty => UsedSlots == 0;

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
    /// Fills compatible existing stacks only. The Heart calls this across every
    /// connected unit before allocating any new slots, matching admin StorageGroup.Insert.
    /// Returns the accepted amount without mutating the caller's Item.
    /// </summary>
    public int TopUp(Item source)
    {
        if (source.IsNull || source.IsAir || source.stack <= 0 || Inactive)
            return 0;

        try
        {
            Item sourceSnapshot = source.Clone();
            if (sourceSnapshot.IsNull || sourceSnapshot.IsAir || sourceSnapshot.stack <= 0)
                return 0;

            List<Item> stagedItems = CloneInventory();
            int remaining = sourceSnapshot.stack;
            int accepted = 0;

            foreach (Item stored in stagedItems)
            {
                if (remaining <= 0)
                    break;
                if (stored.stack >= stored.maxStack
                    || !StorageItemStacking.CanCombine(stored, sourceSnapshot))
                    continue;

                int planned = Math.Min(remaining, stored.maxStack - stored.stack);
                if (planned <= 0)
                    continue;

                ItemLoader.StackItems(
                    stored,
                    sourceSnapshot,
                    out int transferred,
                    infiniteSource: true,
                    numToTransfer: planned);

                if (transferred < 0 || transferred > planned)
                    throw new InvalidOperationException("Native stack hook returned an invalid transfer count.");
                if (transferred <= 0)
                    continue;

                if (sourceSnapshot.favorited)
                    stored.favorited = true;
                if (sourceSnapshot.newAndShiny)
                    stored.newAndShiny = true;

                remaining -= transferred;
                accepted += transferred;
            }

            if (accepted > 0)
                CommitStagedItems(stagedItems);

            return accepted;
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>
    /// Allocates new slots only, after the Heart has attempted top-ups in all
    /// connected units. Returns the accepted amount without mutating the source.
    /// </summary>
    public int AddNewSlots(Item source)
    {
        if (source.IsNull || source.IsAir || source.stack <= 0 || Inactive)
            return 0;

        try
        {
            List<Item> stagedItems = CloneInventory();
            int remaining = source.stack;
            int accepted = 0;
            while (remaining > 0 && stagedItems.Count + quarantinedItems.Count < SlotCapacity)
            {
                Item stored = source.Clone();
                if (stored.IsNull || stored.IsAir)
                    throw new InvalidOperationException("Failed to clone source item for storage.");

                int transfer = Math.Min(remaining, Math.Max(1, stored.maxStack));
                stored.stack = transfer;
                stagedItems.Add(stored);
                remaining -= transfer;
                accepted += transfer;
            }

            if (accepted > 0)
                CommitStagedItems(stagedItems);

            return accepted;
        }
        catch
        {
            return 0;
        }
    }

    /// <summary>Convenience path for a single unit: top up, then allocate new slots.</summary>
    public int Insert(Item source)
    {
        if (source.IsNull || source.IsAir || source.stack <= 0)
            return 0;

        Item snapshot = source.Clone();
        if (snapshot.IsNull || snapshot.IsAir)
            return 0;

        int accepted = TopUp(snapshot);
        snapshot.stack -= accepted;
        if (snapshot.stack > 0)
            accepted += AddNewSlots(snapshot);

        return accepted;
    }

    private List<Item> CloneInventory()
    {
        List<Item> stagedItems = new(items.Count);
        foreach (Item stored in items)
        {
            if (stored.IsNull || stored.IsAir || stored.stack <= 0)
                throw new InvalidOperationException("Storage inventory contains an invalid item.");
            Item clone = stored.Clone();
            if (clone.IsNull || clone.IsAir)
                throw new InvalidOperationException("Failed to clone a stored item.");
            stagedItems.Add(clone);
        }
        return stagedItems;
    }

    private void CommitStagedItems(List<Item> stagedItems)
    {
        items = stagedItems;
        inventoryRevision++;
        try
        {
            RefreshTileFrame();
        }
        catch
        {
            // Inventory is authoritative; tile framing is cosmetic.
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

        // Unresolved records still occupy real storage slots, matching the
        // admin ItemStore representation where unloaded mod items use Type = -1.
        slotCapacity = Math.Max(Capacity, items.Count + quarantinedItems.Count);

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
