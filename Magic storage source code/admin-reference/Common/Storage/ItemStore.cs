using System;
using System.Collections.Generic;
using System.Linq;
using Terraria.ModLoader.IO;

namespace UnifiedStorage.Common.Storage;

/// <summary>One stored stack. Type below 0 means the item belongs to an unloaded mod; Id keeps its save key.</summary>
public class StoredSlot
{
    public int Type;
    public int Prefix;
    public int Stack;
    public string Id;
}

public readonly record struct StoredEntry(int Type, int Prefix, int Stack);

/// <summary>The slots of one storage unit: inserting, extracting and merging stacks.</summary>
public class ItemStore
{
    public int Capacity;
    /// <summary>Goes up on every change, so the server can tell when a unit changed without comparing its items.</summary>
    public int Rev;
    readonly Func<int, int> maxStackOf;
    public List<StoredSlot> Slots = new();

    public ItemStore(int capacity, Func<int, int> maxStackOf)
    {
        Capacity = capacity;
        this.maxStackOf = maxStackOf;
    }

    public int Used => Slots.Count;
    public int Free => Math.Max(0, Capacity - Slots.Count);

    public void SetCapacity(int capacity) { Capacity = Math.Max(capacity, Slots.Count); Rev++; }

    int Max(int type) { int m = maxStackOf(type); return m > 0 ? m : 1; }

    public int Count(int type)
    {
        int n = 0;
        foreach (var s in Slots) if (s.Type == type) n += s.Stack;
        return n;
    }

    public int CountKey(int type, int prefix)
    {
        int n = 0;
        foreach (var s in Slots) if (s.Type == type && s.Prefix == prefix) n += s.Stack;
        return n;
    }

    public int Room(int type, int prefix)
    {
        int max = Max(type);
        int room = Free * max;
        foreach (var s in Slots) if (s.Type == type && s.Prefix == prefix) room += max - s.Stack;
        return room;
    }

    public int TopUp(int type, int prefix, int stack)
    {
        int max = Max(type);
        foreach (var s in Slots)
        {
            if (stack <= 0) break;
            if (s.Type != type || s.Prefix != prefix || s.Stack >= max) continue;
            int add = Math.Min(max - s.Stack, stack);
            s.Stack += add;
            stack -= add;
            Rev++;
        }
        return stack;
    }

    public int AddNew(int type, int prefix, int stack)
    {
        int max = Max(type);
        while (stack > 0 && Slots.Count < Capacity)
        {
            int put = Math.Min(max, stack);
            Slots.Add(new StoredSlot { Type = type, Prefix = prefix, Stack = put });
            stack -= put;
            Rev++;
        }
        return stack;
    }

    /// <summary>Returns the amount that did not fit.</summary>
    public int Insert(int type, int prefix, int stack)
    {
        if (type <= 0 || stack <= 0) return stack;
        return AddNew(type, prefix, TopUp(type, prefix, stack));
    }

    public List<StoredSlot> Extract(int type, int amount, int? prefix = null)
    {
        var output = new List<StoredSlot>();
        for (int i = Slots.Count - 1; i >= 0 && amount > 0; i--)
        {
            var s = Slots[i];
            if (s.Type != type || (prefix.HasValue && s.Prefix != prefix.Value)) continue;
            int take = Math.Min(s.Stack, amount);
            s.Stack -= take;
            amount -= take;
            if (take > 0) Rev++;
            var hit = output.FirstOrDefault(o => o.Prefix == s.Prefix);
            if (hit != null) hit.Stack += take;
            else output.Add(new StoredSlot { Type = type, Prefix = s.Prefix, Stack = take });
            if (s.Stack <= 0) Slots.RemoveAt(i);
        }
        return output;
    }

    public void Compact()
    {
        Rev++;
        var merged = new List<StoredSlot>();
        foreach (var s in Slots)
        {
            if (s.Type < 0) { merged.Add(s); continue; }
            int max = Max(s.Type);
            int left = s.Stack;
            foreach (var m in merged)
            {
                if (left <= 0) break;
                if (m.Type != s.Type || m.Prefix != s.Prefix || m.Stack >= max) continue;
                int add = Math.Min(max - m.Stack, left);
                m.Stack += add;
                left -= add;
            }
            if (left > 0) merged.Add(new StoredSlot { Type = s.Type, Prefix = s.Prefix, Stack = left, Id = s.Id });
        }
        Slots = merged;
    }

    public List<StoredEntry> Entries()
    {
        var map = new Dictionary<(int, int), int>();
        foreach (var s in Slots)
        {
            if (s.Type < 0) continue;
            var key = (s.Type, s.Prefix);
            map[key] = map.TryGetValue(key, out int v) ? v + s.Stack : s.Stack;
        }
        return map.Select(kv => new StoredEntry(kv.Key.Item1, kv.Key.Item2, kv.Value)).ToList();
    }

    public List<TagCompound> ToSave(Func<int, string> toId)
    {
        var list = new List<TagCompound>();
        foreach (var s in Slots)
            list.Add(new TagCompound { ["i"] = s.Type < 0 ? s.Id : toId(s.Type), ["p"] = s.Prefix, ["s"] = s.Stack });
        return list;
    }

    public void LoadSave(IList<TagCompound> list, Func<string, int> fromId)
    {
        Slots = new List<StoredSlot>();
        Rev++;
        if (list == null) return;
        foreach (var e in list)
        {
            string id = e.GetString("i");
            int stack = e.GetInt("s");
            if (string.IsNullOrEmpty(id) || stack <= 0) continue;
            int prefix = e.GetInt("p");
            int type = fromId(id);
            if (type > 0) Slots.Add(new StoredSlot { Type = type, Prefix = prefix, Stack = stack });
            else Slots.Add(new StoredSlot { Type = -1, Id = id, Prefix = prefix, Stack = stack });
        }
        if (Slots.Count > Capacity) Capacity = Slots.Count;
    }
}

/// <summary>Every unit of one network acting as one big store.</summary>
public class StorageGroup
{
    public List<ItemStore> Stores;
    public StorageGroup(IEnumerable<ItemStore> stores = null) => Stores = stores?.ToList() ?? new();

    public int Capacity => Stores.Sum(s => s.Capacity);
    public int Used => Stores.Sum(s => s.Used);

    public int Count(int type) => Stores.Sum(s => s.Count(type));
    public int Room(int type, int prefix) => Stores.Sum(s => s.Room(type, prefix));

    public int Insert(int type, int prefix, int stack)
    {
        if (type <= 0 || stack <= 0) return stack;
        foreach (var s in Stores) stack = s.TopUp(type, prefix, stack);
        foreach (var s in Stores)
        {
            if (stack <= 0) break;
            stack = s.AddNew(type, prefix, stack);
        }
        return stack;
    }

    public List<StoredSlot> Extract(int type, int amount, int? prefix = null)
    {
        var output = new List<StoredSlot>();
        foreach (var s in Stores)
        {
            if (amount <= 0) break;
            foreach (var part in s.Extract(type, amount, prefix))
            {
                amount -= part.Stack;
                var hit = output.FirstOrDefault(o => o.Prefix == part.Prefix);
                if (hit != null) hit.Stack += part.Stack;
                else output.Add(part);
            }
            s.Compact();
        }
        return output;
    }

    public List<StoredEntry> Entries()
    {
        var map = new Dictionary<(int, int), int>();
        foreach (var store in Stores)
            foreach (var e in store.Entries())
            {
                var key = (e.Type, e.Prefix);
                map[key] = map.TryGetValue(key, out int v) ? v + e.Stack : e.Stack;
            }
        return map.Select(kv => new StoredEntry(kv.Key.Item1, kv.Key.Item2, kv.Value)).ToList();
    }
}
