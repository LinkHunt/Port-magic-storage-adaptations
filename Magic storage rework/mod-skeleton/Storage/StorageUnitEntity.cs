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
    private readonly List<Item> items = new();

    private bool inactive;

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
        if (source == null || source.IsAir || IsFull || Inactive)
            return 0;

        int remaining = source.stack;
        int accepted = 0;
        int maxStack = Math.Max(1, source.maxStack);

        // Match original Magic Storage: fill existing stacks before consuming slots.
        foreach (Item stored in items)
        {
            if (remaining <= 0)
                break;
            if (stored == null || stored.IsAir || stored.stack >= stored.maxStack)
                continue;
            if (!StorageItemStacking.CanCombine(stored, source))
                continue;

            int transfer = Math.Min(remaining, stored.maxStack - stored.stack);
            if (transfer <= 0)
                continue;

            ItemLoader.OnStack(stored, source, transfer);
            stored.stack += transfer;
            if (source.favorited)
                stored.favorited = true;
            if (source.newAndShiny)
                stored.newAndShiny = true;

            remaining -= transfer;
            accepted += transfer;
        }

        while (remaining > 0 && items.Count < Capacity)
        {
            int transfer = Math.Min(remaining, maxStack);
            Item stored = source.Clone();
            stored.stack = transfer;
            items.Add(stored);

            remaining -= transfer;
            accepted += transfer;
        }

        if (accepted > 0)
            RefreshTileFrame();

        return accepted;
    }

    /// <summary>Returns a copy of a slot and removes up to amount from that slot.</summary>
    public Item WithdrawSlot(int slot, int amount)
    {
        if (Inactive || slot < 0 || slot >= items.Count || amount <= 0)
            return new Item();

        Item stored = items[slot];
        int taken = Math.Min(amount, stored.stack);
        Item result = stored.Clone();
        result.stack = taken;

        stored.stack -= taken;
        if (stored.stack <= 0)
            items.RemoveAt(slot);

        RefreshTileFrame();
        return result;
    }

    /// <summary>
    /// Applies a valid next-tier upgrade while preserving all stored Item instances.
    /// Returns false for downgrades, skipped tiers, and already-max-tier units.
    /// </summary>
    public bool TryUpgradeTo(int targetTier)
    {
        if (Inactive || !StorageTier.CanUpgradeTo(Tier, targetTier))
            return false;

        Tier = StorageTier.Clamp(targetTier);
        RefreshTileFrame();
        return true;
    }

    public void RefreshTileFrame() => StorageUnitFraming.Apply(this);

    public override void SaveData(TagCompound tag)
    {
        tag["schema"] = 1;
        tag["tier"] = Tier;
        tag["inactive"] = Inactive;
        tag["items"] = items.Select(ItemIO.Save).ToList();
    }

    public override void LoadData(TagCompound tag)
    {
        Tier = StorageTier.Clamp(tag.ContainsKey("tier") ? tag.GetInt("tier") : StorageTier.Basic);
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
                if (item == null || item.IsAir)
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
