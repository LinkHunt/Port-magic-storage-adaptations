using System;
using System.Collections.Generic;
using System.Linq;

namespace UnifiedStorage.Common.Storage;

public class ItemMeta
{
    public int Type;
    public string Name;
    public string Lower;
    public string Mod;
    public string Category;
    public int Rare;
    public int Order;
}

public class ItemQuery
{
    public string Query;
    public IReadOnlyCollection<string> Categories;
    public string Sort = "Type";
    public bool Ascending = true;
}

public class RecipeQuery
{
    public string Query;
    public IReadOnlyCollection<string> Categories;
    /// <summary>"ingredient" matches the query against ingredients instead of results.</summary>
    public string Mode;
    public int OnlyItemType;
    public bool OnlyCraftable;
}

public class ParsedQuery
{
    public List<string> Words = new();
    public List<string> Mods = new();
    public List<string> Cats = new();
    public bool Empty => Words.Count == 0 && Mods.Count == 0 && Cats.Count == 0;
}

/// <summary>Search, category filtering and sorting for items and recipes.</summary>
public static class Catalog
{
    public static readonly string[] Categories =
        { "All", "Weapons", "Tools", "Armor", "Accessories", "Potions", "Placeables", "Ammo", "Materials", "Misc" };

    /// <summary>Item shown on each category button.</summary>
    public static readonly Dictionary<string, int> CategoryIcons = new()
    {
        ["All"] = 48, ["Weapons"] = 4, ["Tools"] = 1, ["Armor"] = 81, ["Accessories"] = 54,
        ["Potions"] = 188, ["Placeables"] = 2, ["Ammo"] = 40, ["Materials"] = 22, ["Misc"] = 50,
    };

    public static readonly string[] Sorts = { "Type", "Name", "Stack", "Rarity", "Mod" };

    public static HashSet<string> CategorySet(IReadOnlyCollection<string> value)
    {
        if (value == null) return null;
        var set = new HashSet<string>(value);
        set.Remove("All");
        return set.Count > 0 ? set : null;
    }

    public static ParsedQuery ParseQuery(string text)
    {
        var q = new ParsedQuery();
        foreach (string raw in (text ?? "").ToLowerInvariant().Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
        {
            if (raw.StartsWith('@') && raw.Length > 1) q.Mods.Add(raw.Substring(1));
            else if (raw.StartsWith('#') && raw.Length > 1) q.Cats.Add(raw.Substring(1));
            else q.Words.Add(raw);
        }
        return q;
    }

    public static bool MatchesItem(ItemMeta meta, ParsedQuery q)
    {
        string name = meta.Lower ?? meta.Name.ToLowerInvariant();
        foreach (string w in q.Words) if (!name.Contains(w)) return false;
        string mod = meta.Mod.ToLowerInvariant();
        foreach (string m in q.Mods) if (!mod.Contains(m)) return false;
        string cat = meta.Category.ToLowerInvariant();
        foreach (string c in q.Cats) if (!cat.StartsWith(c)) return false;
        return true;
    }

    static int Cmp(string a, string b) => string.Compare(a, b, StringComparison.CurrentCultureIgnoreCase);

    public static List<StoredEntry> FilterSortItems(IEnumerable<StoredEntry> entries, Func<int, ItemMeta> metaOf, ItemQuery opts)
    {
        var q = ParseQuery(opts.Query);
        var cat = CategorySet(opts.Categories);
        var list = new List<StoredEntry>();
        foreach (var e in entries)
        {
            var m = metaOf(e.Type);
            if (cat != null && !cat.Contains(m.Category)) continue;
            if (MatchesItem(m, q)) list.Add(e);
        }

        int dir = opts.Ascending ? 1 : -1;
        Func<StoredEntry, StoredEntry, int> cmp = opts.Sort switch
        {
            "Type" => (a, b) => metaOf(a.Type).Order.CompareTo(metaOf(b.Type).Order) is var c && c != 0 ? c : a.Type.CompareTo(b.Type),
            "Name" => (a, b) => Cmp(metaOf(a.Type).Name, metaOf(b.Type).Name),
            "Rarity" => (a, b) => metaOf(b.Type).Rare.CompareTo(metaOf(a.Type).Rare),
            "Stack" => (a, b) => b.Stack.CompareTo(a.Stack),
            "Mod" => (a, b) => Cmp(metaOf(a.Type).Mod, metaOf(b.Type).Mod),
            _ => (a, b) => a.Type.CompareTo(b.Type),
        };

        list.Sort((a, b) =>
        {
            int r = dir * cmp(a, b);
            if (r != 0) return r;
            r = Cmp(metaOf(a.Type).Name, metaOf(b.Type).Name);
            if (r != 0) return r;
            r = a.Type.CompareTo(b.Type);
            return r != 0 ? r : a.Prefix.CompareTo(b.Prefix);
        });
        return list;
    }

    public static List<RecipeDesc> FilterRecipes(IEnumerable<RecipeDesc> descs, Func<int, ItemMeta> metaOf,
        Func<RecipeDesc, bool> craftable, RecipeQuery opts)
    {
        var q = ParseQuery(opts.Query);
        var cat = CategorySet(opts.Categories);
        var list = new List<RecipeDesc>();

        foreach (var d in descs)
        {
            if (opts.OnlyItemType != 0 && d.ResultType != opts.OnlyItemType
                && !d.Ingredients.Any(i => i.Types.Contains(opts.OnlyItemType)))
                continue;

            var rm = metaOf(d.ResultType);
            if (cat != null && !cat.Contains(rm.Category)) continue;

            if (opts.Mode == "ingredient")
            {
                if (!q.Empty && !d.Ingredients.Any(ing => ing.Types.Any(t => MatchesItem(metaOf(t), q)))) continue;
            }
            else if (!MatchesItem(rm, q)) continue;

            if (opts.OnlyCraftable && !craftable(d)) continue;
            list.Add(d);
        }

        var rank = list.ToDictionary(d => d, d => craftable(d) ? 0 : 1);
        return list.OrderBy(d => rank[d]).ThenBy(d => d.ResultType).ThenBy(d => d.Index).ToList();
    }
}
