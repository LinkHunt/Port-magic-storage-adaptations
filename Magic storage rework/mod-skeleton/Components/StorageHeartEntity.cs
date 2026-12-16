using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using magicstoragerework.Storage;
using magicstoragerework.Tiles;

namespace magicstoragerework.Components;

/// <summary>
/// Storage Heart coordinator. The network resolver discovers adjacent units;
/// inventory remains owned by each StorageUnitEntity.
/// </summary>
public sealed class StorageHeartEntity : ModTileEntity
{
    public override bool IsTileValidForEntity(int x, int y)
    {
        if (!WorldGen.InWorld(x, y))
            return false;

        Tile tile = Main.tile[x, y];
        return tile.HasTile
            && tile.TileType == ModContent.TileType<StorageHeartTile>()
            && tile.TileFrameX == 0
            && tile.TileFrameY == 0;
    }

    /// <summary>Resolves the live connected network from this Heart's tile position.</summary>
    public StorageNetworkResult GetNetwork()
        => StorageNetwork.Resolve(Position.X, Position.Y);

    public IReadOnlyList<StorageUnitEntity> GetStorageUnits()
    {
        StorageNetworkResult network = GetNetwork();
        return network.Valid ? network.Units : new List<StorageUnitEntity>();
    }

    public int GetTotalCapacity()
    {
        StorageNetworkResult network = GetNetwork();
        return network.Valid ? network.Capacity : 0;
    }

    public int GetUsedSlots()
    {
        StorageNetworkResult network = GetNetwork();
        return network.Valid ? network.UsedSlots : 0;
    }

    public IEnumerable<Item> GetStoredItems()
        => GetStorageUnits().SelectMany(unit => unit.Items).Where(item => item != null && !item.IsAir);

    /// <summary>Deposits across active connected units and returns the amount accepted.</summary>
    public int Deposit(Item source)
    {
        if (source == null || source.IsAir)
            return 0;

        // Deposit consumes the accepted quantity from the caller's Item, matching
        // the original Magic Storage contract. Any unaccepted remainder stays there.
        int initialStack = source.stack;
        int remaining = initialStack;
        foreach (StorageUnitEntity unit in GetStorageUnits())
        {
            if (remaining <= 0)
                break;

            int accepted = unit.Insert(source);
            remaining -= accepted;
            source.stack = remaining;
        }

        if (remaining <= 0)
            source.TurnToAir();
        else
            source.stack = remaining;

        return initialStack - remaining;
    }

    /// <summary>
    /// Extracts up to one Item stack from the active network. Every affected unit
    /// is cloned and edited first; no live unit is committed until all staging and
    /// stack hooks have completed. The caller receives ownership of the returned
    /// Item and is responsible for delivering it to an inventory or cursor.
    /// </summary>
    public Item Withdraw(Item lookFor, int amount, bool keepOneIfFavorite = false)
    {
        if (lookFor == null || lookFor.IsAir || amount <= 0)
            return new Item();

        StorageNetworkResult network = GetNetwork();
        if (!network.Valid)
            return new Item();

        amount = Math.Min(amount, Math.Max(1, lookFor.maxStack));

        // Each entry is a detached replacement inventory. These are committed
        // only after every unit has finished extraction and every hook succeeded.
        var stagedUnits = new List<(StorageUnitEntity Unit, List<Item> Items)>();
        Item result = null;
        int remaining = amount;

        try
        {
            foreach (StorageUnitEntity unit in network.Units)
            {
                if (remaining <= 0)
                    break;

                List<Item> stagedItems = new(unit.Items.Count);
                foreach (Item stored in unit.Items)
                {
                    if (stored == null || stored.IsAir)
                        return new Item();

                    Item clone = stored.Clone();
                    if (clone == null || clone.IsAir)
                        return new Item();

                    stagedItems.Add(clone);
                }

                bool changed = false;
                for (int i = stagedItems.Count - 1; i >= 0 && remaining > 0; i--)
                {
                    Item stored = stagedItems[i];
                    if (!StorageItemStacking.SameIdentity(lookFor, stored))
                        continue;

                    int available = stored.stack;
                    if (keepOneIfFavorite && stored.favorited && available > 0)
                        available--;

                    if (available <= 0)
                        continue;

                    int allowedFromThisItem = available;
                    if (result == null)
                    {
                        result = stored.Clone();
                        if (result == null || result.IsAir)
                            throw new InvalidOperationException("Failed to clone withdrawn item.");

                        // Seed the result with one item. Subsequent quantities use
                        // BunnyLoader's native stack operation and its stack hooks.
                        result.stack = 1;
                        stored.stack--;
                        remaining--;
                        allowedFromThisItem--;
                        changed = true;

                        if (stored.stack <= 0)
                        {
                            stagedItems.RemoveAt(i);
                            continue;
                        }
                    }

                    int room = Math.Max(0, result.maxStack - result.stack);
                    int planned = Math.Min(remaining, Math.Min(allowedFromThisItem, Math.Min(stored.stack, room)));
                    if (planned <= 0)
                        continue;

                    ItemLoader.StackItems(
                        result,
                        stored,
                        out int transferred,
                        infiniteSource: true,
                        numToTransfer: planned);

                    if (transferred < 0 || transferred > planned)
                        throw new InvalidOperationException("Native stack hook returned an invalid transfer count.");

                    if (transferred <= 0)
                        continue;

                    stored.stack -= transferred;
                    remaining -= transferred;
                    changed = true;

                    if (stored.stack <= 0)
                        stagedItems.RemoveAt(i);
                }

                if (changed)
                    stagedUnits.Add((unit, stagedItems));
            }

            if (result == null || result.IsAir || result.stack <= 0)
                return new Item();

            // All potentially throwing clone/identity/stack-hook work is complete.
            // Each commit is a non-allocating reference swap; frame refresh is guarded.
            foreach (var staged in stagedUnits)
                staged.Unit.CommitInventorySnapshot(staged.Items);

            return result;
        }
        catch
        {
            // Before commit, all mutations exist only in detached snapshots.
            return new Item();
        }
    }

    public override void SaveData(TagCompound tag)
    {
        tag["schema"] = 1;
    }

    public override void LoadData(TagCompound tag)
    {
        // Storage contents are saved by each StorageUnitEntity, not duplicated here.
    }
}
