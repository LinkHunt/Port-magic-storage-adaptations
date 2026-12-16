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
/// Single-player adjacency scan. Connectors are 1x1; Heart, Unit, Storage Access
/// and Crafting Unit are 2x2. All cells are visited, then multi-tile cells are
/// collapsed to their top-left owner. Access/Crafting tiles are network nodes
/// even though their interaction entities are implemented in later slices.
/// A network is usable only when it contains exactly one Heart.
/// </summary>
public static class StorageNetwork
{
    private const int MaxNetworkCells = 6000;
    private static readonly Point16[] Neighbors =
    {
        new Point16(1, 0), new Point16(-1, 0),
        new Point16(0, 1), new Point16(0, -1)
    };

    private enum CellKind { Heart, Unit, Connector, Access, Crafting, Component }

    private static CellKind? KindAt(int x, int y)
    {
        if (!WorldGen.InWorld(x, y))
            return null;

        Tile tile = Main.tile[x, y];
        if (!tile.HasTile)
            return null;

        if (tile.TileType == ModContent.TileType<StorageHeartTile>())
            return CellKind.Heart;
        if (tile.TileType == ModContent.TileType<StorageUnitTile>())
            return CellKind.Unit;
        if (tile.TileType == ModContent.TileType<StorageConnectorTile>())
            return CellKind.Connector;
        if (tile.TileType == ModContent.TileType<StorageAccessTile>())
            return CellKind.Access;
        if (tile.TileType == ModContent.TileType<CraftingAccessTile>())
            return CellKind.Crafting;
        if (tile.TileType == ModContent.TileType<StorageComponentTile>())
            return CellKind.Component;

        return null;
    }

    public static StorageNetworkResult Resolve(int startX, int startY)
    {
        var result = new StorageNetworkResult();
        CellKind? first = KindAt(startX, startY);
        if (first == null)
        {
            result.Error = "NotStorageTile";
            return result;
        }

        var queue = new Queue<Point16>();
        var visited = new HashSet<(int X, int Y)>();
        var owners = new Dictionary<(int X, int Y), CellKind>();
        queue.Enqueue(new Point16((short)startX, (short)startY));
        visited.Add((startX, startY));

        while (queue.Count > 0)
        {
            Point16 current = queue.Dequeue();
            CellKind? kind = KindAt(current.X, current.Y);
            if (kind == null)
                continue;

            Point16 owner = TileObjectData.TopLeft(current.X, current.Y);
            owners[(owner.X, owner.Y)] = kind.Value;

            foreach (Point16 offset in Neighbors)
            {
                int nx = current.X + offset.X;
                int ny = current.Y + offset.Y;
                if (!WorldGen.InWorld(nx, ny) || visited.Contains((nx, ny)))
                    continue;

                CellKind? next = KindAt(nx, ny);
                if (next == null)
                    continue;

                if (visited.Count >= MaxNetworkCells)
                {
                    result.Truncated = true;
                    result.Error = "NetworkLimitExceeded";
                    return result;
                }

                visited.Add((nx, ny));
                queue.Enqueue(new Point16((short)nx, (short)ny));
            }
        }

        var hearts = owners.Where(pair => pair.Value == CellKind.Heart).ToList();
        if (hearts.Count != 1)
        {
            result.Error = hearts.Count == 0 ? "NoHeart" : "MultipleHearts";
            return result;
        }

        if (!TileEntity.TryGet(hearts[0].Key.X, hearts[0].Key.Y, out StorageHeartEntity heart))
        {
            result.Error = "HeartEntityMissing";
            return result;
        }

        result.Heart = heart;

        // Stable world-coordinate order makes deposit distribution repeatable
        // between repeated scans instead of depending on dictionary enumeration.
        foreach (var owner in owners.OrderBy(pair => pair.Key.Y).ThenBy(pair => pair.Key.X))
        {
            switch (owner.Value)
            {
                case CellKind.Unit:
                    if (!TileEntity.TryGet(owner.Key.X, owner.Key.Y, out StorageUnitEntity unit))
                    {
                        // Fail closed: silently omitting a placed unit could make
                        // the Heart appear usable while part of its inventory is absent.
                        result.Units.Clear();
                        result.Accesses.Clear();
                        result.CraftingUnits.Clear();
                        result.Heart = null;
                        result.Error = "StorageUnitEntityMissing";
                        return result;
                    }

                    if (!unit.SynchronizeTierFromTile())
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
                        result.Capacity += unit.Capacity;
                    }
                    break;
                case CellKind.Access:
                    result.Accesses.Add(new Point16((short)owner.Key.X, (short)owner.Key.Y));
                    break;
                case CellKind.Crafting:
                    result.CraftingUnits.Add(new Point16((short)owner.Key.X, (short)owner.Key.Y));
                    break;
            }
        }

        result.Valid = true;
        return result;
    }
}
