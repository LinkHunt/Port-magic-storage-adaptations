using System;
using System.Collections.Generic;
using System.Linq;

namespace UnifiedStorage.Common.Storage;

public record InvEntry(int Slot, int Type, int Prefix, int Stack, bool Favorited);

/// <summary>The player inventory as seen by the transfer logic.</summary>
public interface IInventory
{
    List<InvEntry> Entries();
    int Take(int slot, int n);
    int TakeType(int type, int n);
    int Room(int type, int prefix);
    int Give(int type, int prefix, int n);
    bool Blocked(int type);
}

/// <summary>Where crafting ingredients are pulled from and returned to.</summary>
public interface IPools
{
    int Take(int type, int amount);
    void Give(int type, int amount);
}

/// <summary>Moving items between the player and the network: deposit, withdraw, stacking and the crafting pools.</summary>
public static class Transfer
{
    static int DepositSlot(StorageGroup group, IInventory inv, InvEntry e)
    {
        if (inv.Blocked(e.Type)) return 0;
        int n = Math.Min(e.Stack, group.Room(e.Type, e.Prefix));
        if (n <= 0) return 0;
        int removed = inv.Take(e.Slot, n);
        if (removed <= 0) return 0;
        int left = group.Insert(e.Type, e.Prefix, removed);
        if (left > 0) inv.Give(e.Type, e.Prefix, left);
        return removed - left;
    }

    public static int DepositSlotPublic(StorageGroup group, IInventory inv, InvEntry e) => DepositSlot(group, inv, e);

    static bool InRange(InvEntry e)
        => e.Slot >= StorageDefs.DepositFirstSlot && e.Slot <= StorageDefs.DepositLastSlot && !e.Favorited;

    public static int DepositAll(StorageGroup group, IInventory inv)
    {
        int moved = 0;
        foreach (var e in inv.Entries()) if (InRange(e)) moved += DepositSlot(group, inv, e);
        return moved;
    }

    public static int QuickStack(StorageGroup group, IInventory inv)
    {
        int moved = 0;
        foreach (var e in inv.Entries())
            if (InRange(e) && group.Count(e.Type) > 0) moved += DepositSlot(group, inv, e);
        return moved;
    }

    public static int SimilarStack(StorageGroup group, IInventory inv, Func<int, string> categoryOf)
    {
        int moved = QuickStack(group, inv);
        var cats = new HashSet<string>();
        foreach (var s in group.Entries())
        {
            string c = categoryOf(s.Type);
            if (!string.IsNullOrEmpty(c) && c != "Misc") cats.Add(c);
        }
        foreach (var e in inv.Entries())
            if (InRange(e) && cats.Contains(categoryOf(e.Type))) moved += DepositSlot(group, inv, e);
        return moved;
    }

    public static int Withdraw(StorageGroup group, IInventory inv, int type, int prefix, int amount)
    {
        int n = Math.Min(amount, inv.Room(type, prefix));
        if (n <= 0) return 0;
        int got = group.Extract(type, n, prefix).Sum(p => p.Stack);
        if (got <= 0) return 0;
        int placed = inv.Give(type, prefix, got);
        if (placed < got) group.Insert(type, prefix, got - placed);
        return placed;
    }

    public static int WithdrawAll(StorageGroup group, IInventory inv)
    {
        int moved = 0;
        foreach (var e in group.Entries()) moved += Withdraw(group, inv, e.Type, e.Prefix, e.Stack);
        return moved;
    }

    sealed class Taken { public bool Storage; public int Type; public int Prefix; public int Stack; }

    sealed class Pools : IPools
    {
        readonly StorageGroup group;
        readonly IInventory inv;
        readonly List<Taken> log = new();
        public Pools(StorageGroup g, IInventory i) { group = g; inv = i; }

        public int Take(int type, int amount)
        {
            int got = 0;
            foreach (var p in group.Extract(type, amount))
            {
                log.Add(new Taken { Storage = true, Type = type, Prefix = p.Prefix, Stack = p.Stack });
                got += p.Stack;
            }
            if (got < amount)
            {
                int fromInv = inv.TakeType(type, amount - got);
                if (fromInv > 0) log.Add(new Taken { Storage = false, Type = type, Prefix = 0, Stack = fromInv });
                got += fromInv;
            }
            return got;
        }

        public void Give(int type, int amount)
        {
            for (int i = log.Count - 1; i >= 0 && amount > 0; i--)
            {
                var rec = log[i];
                if (rec.Type != type || rec.Stack <= 0) continue;
                int back = Math.Min(rec.Stack, amount);
                rec.Stack -= back;
                amount -= back;
                if (rec.Storage)
                {
                    int left = group.Insert(type, rec.Prefix, back);
                    if (left > 0) inv.Give(type, rec.Prefix, left);
                }
                else
                {
                    int placed = inv.Give(type, rec.Prefix, back);
                    if (placed < back) group.Insert(type, rec.Prefix, back - placed);
                }
            }
        }
    }

    public static IPools MakePools(StorageGroup group, IInventory inv) => new Pools(group, inv);

    public static Action<int, int> MakeDeliver(IInventory inv, Func<int, int> maxStackOf, Action<int, int> drop)
    {
        return (type, stack) =>
        {
            int max = Math.Max(1, maxStackOf(type));
            while (stack > 0)
            {
                int chunk = Math.Min(max, stack);
                int placed = inv.Give(type, 0, chunk);
                if (placed < chunk) drop(type, chunk - placed);
                stack -= chunk;
            }
        };
    }

    public static Func<int, int> MakeCounter(StorageGroup group, IInventory inv)
    {
        var totals = new Dictionary<int, int>();
        foreach (var e in group.Entries()) totals[e.Type] = totals.GetValueOrDefault(e.Type) + e.Stack;
        foreach (var e in inv.Entries()) totals[e.Type] = totals.GetValueOrDefault(e.Type) + e.Stack;
        return type => totals.GetValueOrDefault(type);
    }
}
