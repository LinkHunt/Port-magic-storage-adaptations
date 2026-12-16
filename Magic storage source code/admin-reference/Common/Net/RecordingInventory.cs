using System.Collections.Generic;
using Terraria;
using UnifiedStorage.Common.Storage;

namespace UnifiedStorage.Common.Net;

/// <summary>
/// Wraps the player's inventory and remembers what leaves it. The deposit logic runs on it unchanged against the copy of the network,
/// and what was removed is then sent to the host as the deposit.
/// </summary>
public sealed class RecordingInventory : IInventory
{
    readonly Player player;
    readonly IInventory inner;
    readonly List<WireStack> moves = new();

    public RecordingInventory(Player player, IInventory inner)
    {
        this.player = player;
        this.inner = inner;
    }

    public List<InvEntry> Entries() => inner.Entries();

    public int Take(int slot, int n)
    {
        Item it = player.inventory[slot];
        int type = it.type, prefix = it.prefix;
        int got = inner.Take(slot, n);
        if (got > 0) moves.Add(NetItems.Of(type, prefix, got));
        return got;
    }

    public int TakeType(int type, int n)
    {
        int got = inner.TakeType(type, n);
        if (got > 0) moves.Add(NetItems.Of(type, 0, got));
        return got;
    }

    public int Room(int type, int prefix) => inner.Room(type, prefix);

    public int Give(int type, int prefix, int n)
    {
        int placed = inner.Give(type, prefix, n);
        if (placed > 0) moves.Add(NetItems.Of(type, prefix, -placed));
        return placed;
    }

    public bool Blocked(int type) => inner.Blocked(type);

    /// <summary>What really left the inventory: everything taken minus everything put back.</summary>
    public List<WireStack> Removed()
    {
        var order = new List<(string, int)>();
        var sums = new Dictionary<(string, int), int>();
        foreach (var m in moves)
        {
            var key = (m.Id, m.Prefix);
            if (!sums.ContainsKey(key)) { sums[key] = 0; order.Add(key); }
            sums[key] += m.Stack;
        }
        var list = new List<WireStack>();
        foreach (var key in order)
            if (sums[key] > 0) list.Add(new WireStack(key.Item1, key.Item2, sums[key]));
        return list;
    }
}
