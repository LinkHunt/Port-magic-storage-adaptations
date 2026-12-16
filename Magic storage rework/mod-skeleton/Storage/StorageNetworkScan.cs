using System;
using System.Collections.Generic;

namespace magicstoragerework.Storage;

internal enum StorageCellKind
{
    Heart,
    Unit,
    Connector,
    Access,
    Crafting
}

internal sealed class StorageNetworkScanResult
{
    public Dictionary<(int X, int Y), StorageCellKind> Cells { get; } = new();
    public bool Truncated { get; internal set; }
}

internal sealed class StorageNetworkSummary
{
    public Dictionary<StorageCellKind, List<(int X, int Y)>> ByKind { get; } = new();
    public (int X, int Y)? Heart { get; internal set; }
    public int HeartCount { get; internal set; }
    public bool Valid { get; internal set; }
    public string Error { get; internal set; }

    public List<(int X, int Y)> Of(StorageCellKind kind)
        => ByKind.TryGetValue(kind, out var values) ? values : new();
}

/// <summary>
/// BunnyLoader admin-reference network algorithm: scan four-neighbour storage
/// cells first, then collapse multi-tile cells to their TileObjectData top-left
/// owner. Kept separate from entity resolution like NetworkScan/NetworkAccess.
/// </summary>
internal static class StorageNetworkScan
{
    private static readonly (int X, int Y)[] Neighbors =
    {
        (1, 0), (-1, 0), (0, 1), (0, -1)
    };

    public static StorageNetworkScanResult Scan(
        int startX,
        int startY,
        Func<int, int, StorageCellKind?> kindAt,
        int limit)
    {
        var result = new StorageNetworkScanResult();
        StorageCellKind? first = kindAt(startX, startY);
        if (first == null)
            return result;

        var queue = new List<(int X, int Y)> { (startX, startY) };
        result.Cells[(startX, startY)] = first.Value;

        for (int head = 0; head < queue.Count; head++)
        {
            var current = queue[head];
            foreach (var offset in Neighbors)
            {
                int nx = current.X + offset.X;
                int ny = current.Y + offset.Y;
                if (result.Cells.ContainsKey((nx, ny)))
                    continue;

                StorageCellKind? next = kindAt(nx, ny);
                if (next == null)
                    continue;

                if (result.Cells.Count >= limit)
                {
                    result.Truncated = true;
                    return result;
                }

                result.Cells[(nx, ny)] = next.Value;
                queue.Add((nx, ny));
            }
        }

        return result;
    }

    public static StorageNetworkSummary Summarize(
        Dictionary<(int X, int Y), StorageCellKind> cells,
        Func<int, int, (int X, int Y)?> ownerAt)
    {
        var owners = new Dictionary<(int X, int Y), StorageCellKind>();
        foreach (var entry in cells)
        {
            var owner = ownerAt(entry.Key.X, entry.Key.Y);
            if (owner == null)
                continue;

            var key = (owner.Value.X, owner.Value.Y);
            if (!owners.ContainsKey(key))
                owners[key] = entry.Value;
        }

        var summary = new StorageNetworkSummary();
        foreach (var owner in owners)
        {
            if (!summary.ByKind.TryGetValue(owner.Value, out var values))
                summary.ByKind[owner.Value] = values = new List<(int X, int Y)>();
            values.Add(owner.Key);
        }

        var hearts = summary.Of(StorageCellKind.Heart);
        summary.HeartCount = hearts.Count;
        summary.Heart = hearts.Count == 1 ? hearts[0] : null;
        summary.Valid = hearts.Count == 1;
        summary.Error = hearts.Count == 0
            ? "NoHeart"
            : hearts.Count > 1 ? "MultipleHearts" : null;
        return summary;
    }
}
