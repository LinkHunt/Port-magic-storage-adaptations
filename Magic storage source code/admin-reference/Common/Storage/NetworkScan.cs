using System;
using System.Collections.Generic;

namespace UnifiedStorage.Common.Storage;

public record OwnerRef(NetKind Kind, int X, int Y);

public class ScanResult
{
    public Dictionary<(int X, int Y), NetKind> Cells = new();
    public bool Truncated;
}

public class NetworkSummary
{
    public Dictionary<NetKind, List<OwnerRef>> ByKind = new();
    public OwnerRef Heart;
    public int HeartCount;
    public bool Valid;
    public string Error;

    public List<OwnerRef> Of(NetKind kind) => ByKind.TryGetValue(kind, out var l) ? l : new();
}

/// <summary>Finds a network by flood fill over 4-neighbour storage tiles.</summary>
public static class NetworkScan
{
    static readonly (int dx, int dy)[] Neighbors = { (1, 0), (-1, 0), (0, 1), (0, -1) };

    public static ScanResult Scan(int startX, int startY, Func<int, int, NetKind?> kindAt, int limit)
    {
        var result = new ScanResult();
        var first = kindAt(startX, startY);
        if (first == null) return result;

        var queue = new List<(int, int)> { (startX, startY) };
        result.Cells[(startX, startY)] = first.Value;

        for (int head = 0; head < queue.Count; head++)
        {
            var (x, y) = queue[head];
            foreach (var (dx, dy) in Neighbors)
            {
                int nx = x + dx, ny = y + dy;
                if (result.Cells.ContainsKey((nx, ny))) continue;
                var kind = kindAt(nx, ny);
                if (kind == null) continue;
                if (result.Cells.Count >= limit) { result.Truncated = true; return result; }
                result.Cells[(nx, ny)] = kind.Value;
                queue.Add((nx, ny));
            }
        }
        return result;
    }

    /// <summary>Collapses cells into one owner (top-left origin) per multi-tile.</summary>
    public static NetworkSummary Summarize(Dictionary<(int X, int Y), NetKind> cells, Func<int, int, (int X, int Y)?> ownerAt)
    {
        var owners = new Dictionary<(int, int), OwnerRef>();
        foreach (var (pos, kind) in cells)
        {
            var o = ownerAt(pos.X, pos.Y);
            if (o == null) continue;
            var key = (o.Value.X, o.Value.Y);
            if (!owners.ContainsKey(key)) owners[key] = new OwnerRef(kind, key.Item1, key.Item2);
        }

        var sum = new NetworkSummary();
        foreach (var o in owners.Values)
        {
            if (!sum.ByKind.TryGetValue(o.Kind, out var list)) sum.ByKind[o.Kind] = list = new();
            list.Add(o);
        }
        var hearts = sum.Of(NetKind.Heart);
        sum.HeartCount = hearts.Count;
        sum.Heart = hearts.Count == 1 ? hearts[0] : null;
        sum.Valid = hearts.Count == 1;
        sum.Error = hearts.Count == 0 ? "NoHeart" : hearts.Count > 1 ? "MultipleHearts" : null;
        return sum;
    }
}
