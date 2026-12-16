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

    public override void SaveData(TagCompound tag)
    {
        tag["schema"] = 1;
    }

    public override void LoadData(TagCompound tag)
    {
        // Storage contents are saved by each StorageUnitEntity, not duplicated here.
    }
}
