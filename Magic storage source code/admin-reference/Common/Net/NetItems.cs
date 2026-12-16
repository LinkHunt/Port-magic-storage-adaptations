using System;
using System.Collections.Generic;
using System.IO;
using UnifiedStorage.Common.Game;
using UnifiedStorage.Common.Storage;

namespace UnifiedStorage.Common.Net;

/// <summary>One stack on the wire. The id is the mod's stable save id ("v:123" or "m:Mod/Item"), which means the same item on every machine.</summary>
public readonly record struct WireStack(string Id, int Prefix, int Stack);

/// <summary>Writing and reading lists of stacks. Each distinct id is sent once per list.</summary>
public static class NetItems
{
    public const int MaxEntries = 8000;

    public static void Write(BinaryWriter w, IReadOnlyList<WireStack> list)
    {
        var table = new List<string>();
        var index = new Dictionary<string, int>();
        foreach (var s in list)
        {
            if (index.ContainsKey(s.Id)) continue;
            index[s.Id] = table.Count;
            table.Add(s.Id);
        }
        w.Write7BitEncodedInt(table.Count);
        foreach (string id in table) w.Write(id);
        w.Write7BitEncodedInt(list.Count);
        foreach (var s in list)
        {
            w.Write7BitEncodedInt(index[s.Id]);
            w.Write7BitEncodedInt(s.Prefix);
            w.Write7BitEncodedInt(s.Stack);
        }
    }

    public static List<WireStack> Read(BinaryReader r)
    {
        int tableCount = r.Read7BitEncodedInt();
        if (tableCount < 0 || tableCount > MaxEntries) throw new InvalidDataException("item table too large");
        var table = new string[tableCount];
        for (int i = 0; i < tableCount; i++) table[i] = r.ReadString();

        int count = r.Read7BitEncodedInt();
        if (count < 0 || count > MaxEntries) throw new InvalidDataException("item list too large");
        var list = new List<WireStack>(count);
        for (int i = 0; i < count; i++)
        {
            int at = r.Read7BitEncodedInt();
            int prefix = r.Read7BitEncodedInt();
            int stack = r.Read7BitEncodedInt();
            if (at < 0 || at >= tableCount) throw new InvalidDataException("bad item index");
            list.Add(new WireStack(table[at], prefix, stack));
        }
        return list;
    }

    public static WireStack Of(int type, int prefix, int stack) => new(ItemIds.ToId(type), prefix, stack);

    public static WireStack Of(StoredSlot s) => new(s.Type < 0 ? s.Id : ItemIds.ToId(s.Type), s.Prefix, s.Stack);

    /// <summary>Same type and prefix added together, in first-seen order.</summary>
    public static List<WireStack> Merge(IEnumerable<WireStack> stacks)
    {
        var order = new List<(string, int)>();
        var sums = new Dictionary<(string, int), int>();
        foreach (var s in stacks)
        {
            if (s.Stack <= 0) continue;
            var key = (s.Id, s.Prefix);
            if (!sums.ContainsKey(key)) { sums[key] = 0; order.Add(key); }
            sums[key] += s.Stack;
        }
        var merged = new List<WireStack>(order.Count);
        foreach (var key in order) merged.Add(new WireStack(key.Item1, key.Item2, sums[key]));
        return merged;
    }

    public static int Total(IEnumerable<WireStack> stacks)
    {
        int n = 0;
        foreach (var s in stacks) n += s.Stack;
        return n;
    }

    /// <summary>Fills a store from wire stacks. Items of mods that are not loaded keep their id so they are not lost.</summary>
    public static void Fill(ItemStore store, IEnumerable<WireStack> stacks)
    {
        store.Slots = new List<StoredSlot>();
        foreach (var s in stacks)
        {
            if (s.Stack <= 0 || string.IsNullOrEmpty(s.Id)) continue;
            int type = ItemIds.FromId(s.Id);
            store.Slots.Add(type > 0
                ? new StoredSlot { Type = type, Prefix = s.Prefix, Stack = s.Stack }
                : new StoredSlot { Type = -1, Id = s.Id, Prefix = s.Prefix, Stack = s.Stack });
        }
        if (store.Slots.Count > store.Capacity) store.Capacity = store.Slots.Count;
        store.Rev++;
    }

    public static List<WireStack> Of(ItemStore store)
    {
        var list = new List<WireStack>(store.Slots.Count);
        foreach (var s in store.Slots) list.Add(Of(s));
        return list;
    }
}
