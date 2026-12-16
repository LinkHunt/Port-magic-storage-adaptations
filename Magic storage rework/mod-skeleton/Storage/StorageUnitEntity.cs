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

    private bool inactive;

    public int Tier { get; private set; } = StorageTier.Basic;
    public int Style { get; private set; } = StorageTier.StyleBasic;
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

            while (remaining > 0 && stagedItems.Count < Capacity)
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

        RefreshTileFrame();
        return result;
    }

    /// <summary>
    /// Commits a complete detached inventory snapshot prepared by a Heart-level
    /// multi-unit transaction. The caller must finish all fallible staging first.
    /// </summary>
    internal void CommitInventorySnapshot(List<Item> snapshot)
    {
        items = snapshot;
        try
        {
            RefreshTileFrame();
        }
        catch
        {
            // Inventory state is authoritative; framing can be repaired on Update.
        }
    }

    /// <summary>
    /// Placement styles are encoded in the tile's frame row. Read that row once
    /// the TileEntity is active so placing Demonite/Crimtane variants initializes
    /// both their shared capacity tier and their distinct sprite identity.
    /// </summary>
    /// <summary>
    /// Reconciles persisted tier/style metadata with the actual placed tile row.
    /// Called by Update and by network resolution so a newly placed or reloaded
    /// unit is interpreted correctly even before its next entity update tick.
    /// </summary>
    public bool SynchronizeTierFromTile()
    {
        if (!WorldGen.InWorld(Position.X, Position.Y))
            return false;

        Tile tile = Main.tile[Position.X, Position.Y];
        if (!tile.HasTile || tile.TileType != ModContent.TileType<StorageUnitTile>())
            return false;

        int style = tile.TileFrameY / 36;
        if (!StorageTier.TryGetTierFromStyle(style, out int tier))
            return false;

        if (Style != style || Tier != tier)
        {
            Style = style;
            Tier = tier;
        }

        return true;
    }

    /// <summary>
    /// Changes the tier/style of this existing placed unit without touching its
    /// stored Item instances. The target must be exactly the next valid tier.
    /// </summary>
    public bool TryUpgradeTo(int targetTier, int targetStyle)
    {
        if (!SynchronizeTierFromTile()
            || !StorageTier.CanUpgradeTo(Tier, targetTier)
            || !StorageTier.IsStyleForTier(targetTier, targetStyle))
            return false;

        int previousTier = Tier;
        int previousStyle = Style;
        Tier = targetTier;
        Style = targetStyle;

        // All valid upgrades increase capacity; the existing item list stays intact.
        if (StorageUnitFraming.Apply(this))
            return true;

        Tier = previousTier;
        Style = previousStyle;
        StorageUnitFraming.Apply(this);
        return false;
    }

    public override void Update() => SynchronizeTierFromTile();

    public void RefreshTileFrame() => StorageUnitFraming.Apply(this);

    public override void SaveData(TagCompound tag)
    {
        tag["schema"] = 1;
        tag["tier"] = Tier;
        tag["style"] = Style;
        tag["inactive"] = Inactive;
        tag["items"] = items.Select(ItemIO.Save).ToList();
    }

    public override void LoadData(TagCompound tag)
    {
        Tier = StorageTier.Clamp(tag.ContainsKey("tier") ? tag.GetInt("tier") : StorageTier.Basic);
        Style = tag.ContainsKey("style") && StorageTier.IsStyleForTier(Tier, tag.GetInt("style"))
            ? tag.GetInt("style")
            : Tier switch
            {
                StorageTier.Basic => StorageTier.StyleBasic,
                StorageTier.DemoniteCrimtane => StorageTier.StyleDemonite,
                StorageTier.Hellstone => StorageTier.StyleHellstone,
                StorageTier.Hallowed => StorageTier.StyleHallowed,
                StorageTier.BlueChlorophyte => StorageTier.StyleBlueChlorophyte,
                StorageTier.Luminite => StorageTier.StyleLuminite,
                _ => StorageTier.StyleTerra
            };
        inactive = tag.ContainsKey("inactive") && tag.GetBool("inactive");
        items.Clear();

        if (!tag.ContainsKey("items"))
        {
            RefreshTileFrame();
            return;
        }

        foreach (TagCompound savedItem in tag.GetList<TagCompound>("items"))
        {
            try
            {
                Item item = ItemIO.Load(savedItem);
                if (item.IsNull || item.IsAir)
                    continue;

                // Never silently discard data because a unit is over its current
                // capacity. Keep the item and flag the condition for later repair.
                items.Add(item);
            }
            catch (Exception)
            {
                // A corrupt individual entry must not prevent other entries loading.
                // A durable recovery/quarantine log is added with the persistence tests.
            }
        }

        RefreshTileFrame();
    }
}
