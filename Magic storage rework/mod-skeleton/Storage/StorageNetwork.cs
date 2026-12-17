using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Terraria.ObjectData;
using magicstoragerework.Components;
using magicstoragerework.Tiles;

namespace magicstoragerework.Storage;

public sealed class StorageNetworkResult
{
    public bool Valid { get; internal set; }
    public bool Truncated { get; internal set; }
    public string Error { get; internal set; }
    public StorageHeartEntity Heart { get; internal set; }
    public List<StorageUnitEntity> Units { get; } = new();
    public List<Point16> Accesses { get; } = new();
    public List<Point16> CraftingUnits { get; } = new();
    public int UsedSlots { get; internal set; }
    public int Capacity { get; internal set; }
}

/// <summary>
/// Entity-resolution layer corresponding to the admin reference's
/// NetworkAccess.Resolve. Discovery and owner summarization live in
/// StorageNetworkScan; this class resolves the resulting owners to TileEntities.
/// </summary>
public static class StorageNetwork
{
    private const int MaxNetworkCells = 6000;

    private static StorageCellKind? KindAt(int x, int y)
    {
        if (!WorldGen.InWorld(x, y))
            return null;

        Tile tile = Main.tile[x, y];
        if (!tile.HasTile)
            return null;

        if (tile.TileType == ModContent.TileType<StorageHeartTile>())
            return StorageCellKind.Heart;
        if (tile.TileType == ModContent.TileType<StorageUnitTile>())
            return StorageCellKind.Unit;
        if (tile.TileType == ModContent.TileType<StorageConnectorTile>())
            return StorageCellKind.Connector;
        if (tile.TileType == ModContent.TileType<StorageAccessTile>())
            return StorageCellKind.Access;
        if (tile.TileType == ModContent.TileType<CraftingAccessTile>())
            return StorageCellKind.Crafting;

        return null;
    }

    private static (int X, int Y)? OwnerAt(int x, int y)
    {
        Point16 topLeft = TileObjectData.TopLeft(x, y);
        return (topLeft.X, topLeft.Y);
    }

    public static bool IsStorageTile(int x, int y) => KindAt(x, y) != null;

    public static StorageNetworkResult Resolve(int startX, int startY)
    {
        var result = new StorageNetworkResult();
        if (KindAt(startX, startY) == null)
        {
            result.Error = "NotStorageTile";
            return result;
        }

        StorageNetworkScanResult scan = StorageNetworkScan.Scan(
            startX, startY, KindAt, MaxNetworkCells);
        result.Truncated = scan.Truncated;
        if (scan.Truncated)
        {
            result.Error = "NetworkLimitExceeded";
            return result;
        }

        StorageNetworkSummary summary = StorageNetworkScan.Summarize(
            scan.Cells, OwnerAt);
        if (!summary.Valid || summary.Heart == null)
        {
            result.Error = summary.Error;
            return result;
        }

        var heartPosition = summary.Heart.Value;
        if (!TileEntity.TryGet(heartPosition.X, heartPosition.Y, out StorageHeartEntity heart))
        {
            result.Error = "HeartEntityMissing";
            return result;
        }

        result.Heart = heart;

        // Keep deterministic ordering for repeatable deposit distribution.
        foreach (var owner in summary.Of(StorageCellKind.Unit)
                     .OrderBy(position => position.Y)
                     .ThenBy(position => position.X))
        {
            if (!TileEntity.TryGet(owner.X, owner.Y, out StorageUnitEntity unit))
            {
                // Unlike the admin reference's permissive omission, MSR fails
                // closed: an unresolved placed unit must never vanish from the
                // network's visible capacity/inventory.
                result.Units.Clear();
                result.Accesses.Clear();
                result.CraftingUnits.Clear();
                result.Heart = null;
                result.Error = "StorageUnitEntityMissing";
                return result;
            }

            if (!unit.IsTileValidForEntity(unit.Position.X, unit.Position.Y))
            {
                result.Units.Clear();
                result.Accesses.Clear();
                result.CraftingUnits.Clear();
                result.Heart = null;
                result.Error = "StorageUnitTileInvalid";
                return result;
            }

            if (!unit.Inactive)
            {
                result.Units.Add(unit);
                result.UsedSlots += unit.UsedSlots;
                result.Capacity += unit.EffectiveCapacity;
            }
        }

        foreach (var position in summary.Of(StorageCellKind.Access))
            result.Accesses.Add(new Point16((short)position.X, (short)position.Y));

        foreach (var position in summary.Of(StorageCellKind.Crafting))
            result.CraftingUnits.Add(new Point16((short)position.X, (short)position.Y));

        result.Valid = true;
        return result;
    }
}
