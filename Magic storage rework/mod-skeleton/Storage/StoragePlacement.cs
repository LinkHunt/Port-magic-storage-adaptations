using System.Collections.Generic;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using magicstoragerework.Tiles;

namespace magicstoragerework.Storage;

/// <summary>
/// Mirrors original Magic Storage's placement guard: a new component may join
/// zero or one existing storage centers, but cannot bridge two Hearts together.
/// The admin reference does not implement this original-game restriction.
/// </summary>
public static class StoragePlacement
{
    private static readonly Point16[] Neighbors2x2 =
    {
        new Point16(-1, 0),
        new Point16(0, -1),
        new Point16(1, -1),
        new Point16(2, 0),
        new Point16(2, 1),
        new Point16(1, 2),
        new Point16(0, 2),
        new Point16(-1, 1)
    };

    private static readonly Point16[] Neighbors1x1 =
    {
        new Point16(-1, 0),
        new Point16(0, -1),
        new Point16(1, 0),
        new Point16(0, 1)
    };

    private static bool InWorld(int x, int y)
        => x >= 0 && y >= 0 && x < Main.maxTilesX && y < Main.maxTilesY;

    private static bool IsStorageComponent(ushort type)
        => type == ModContent.TileType<StorageHeartTile>()
        || type == ModContent.TileType<StorageUnitTile>()
        || type == ModContent.TileType<StorageConnectorTile>()
        || type == ModContent.TileType<StorageAccessTile>()
        || type == ModContent.TileType<CraftingAccessTile>()
        || type == ModContent.TileType<StorageComponentTile>();

    private static bool IsHeart(ushort type)
        => type == ModContent.TileType<StorageHeartTile>();

    private static IEnumerable<Point16> AdjacentComponents(Point16 position)
    {
        if (!InWorld(position.X, position.Y))
            yield break;

        Tile origin = Main.tile[position.X, position.Y];
        bool connectorOrigin = origin.HasTile
            && origin.TileType == ModContent.TileType<StorageConnectorTile>();
        Point16[] offsets = connectorOrigin ? Neighbors1x1 : Neighbors2x2;

        foreach (Point16 offset in offsets)
        {
            int x = position.X + offset.X;
            int y = position.Y + offset.Y;
            if (!InWorld(x, y))
                continue;

            Tile tile = Main.tile[x, y];
            if (!tile.HasTile || !IsStorageComponent(tile.TileType))
                continue;

            if (tile.TileType != ModContent.TileType<StorageConnectorTile>())
            {
                if (tile.TileFrameX % 36 == 18)
                    x--;
                if (tile.TileFrameY % 36 == 18)
                    y--;
            }

            if (InWorld(x, y))
                yield return new Point16((short)x, (short)y);
        }
    }

    /// <summary>TileObjectData placement hook. Returns -1 when placement would merge two Hearts.</summary>
    public static int CanPlace(int i, int j, int type, int style, int direction, int alternate)
    {
        int heartCount = IsHeart((ushort)type) ? 1 : 0;
        Point16 start = new((short)(i - 1), (short)(j - 1));
        var explored = new HashSet<Point16> { start };
        var queue = new Queue<Point16>();

        foreach (Point16 adjacent in AdjacentComponents(start))
            queue.Enqueue(adjacent);

        while (queue.Count > 0)
        {
            Point16 current = queue.Dequeue();
            if (!explored.Add(current))
                continue;

            if (!InWorld(current.X, current.Y))
                continue;

            Tile tile = Main.tile[current.X, current.Y];
            if (!tile.HasTile || !IsStorageComponent(tile.TileType))
                continue;

            if (IsHeart(tile.TileType) && ++heartCount >= 2)
                return -1;

            foreach (Point16 adjacent in AdjacentComponents(current))
                if (!explored.Contains(adjacent))
                    queue.Enqueue(adjacent);
        }

        return heartCount;
    }
}
