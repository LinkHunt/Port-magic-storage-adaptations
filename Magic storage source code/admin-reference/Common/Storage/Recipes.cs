using System;
using System.Collections.Generic;
using System.Linq;

namespace UnifiedStorage.Common.Storage;

public class IngredientDesc
{
    public int[] Types;
    public int Stack;
    public bool Group;
    public int Placeholder;
}

public record RecipeCondition(string Text, Func<bool> Test);

public class RecipeDesc
{
    public int Index;
    public int ResultType;
    public int ResultStack;
    public List<IngredientDesc> Ingredients = new();
    public int[] Stations = Array.Empty<int>();
    /// <summary>True when the graveyard is the only environment need (it can be satisfied by installed gravestones).</summary>
    public bool NeedGraveyardOnly;
    public List<RecipeCondition> Conditions = new();
    public bool Simple = true;
    /// <summary>True for a shimmer transmutation shown for information. It can never be crafted.</summary>
    public bool Shimmer;
}

public class RecipeCtx
{
    public Func<int, int> Count;
    public Func<int, bool> HasStation;
    public bool Graveyard;
}

public record MissingIngredient(int[] Types, int Need, int Have);
public record PlanStep(int Type, int Amount);

public class IngredientPlan
{
    public bool Ok;
    public List<PlanStep> Plan = new();
    public List<MissingIngredient> Missing = new();
}

public class RecipeEval
{
    public bool Craftable;
    public List<PlanStep> Plan = new();
    public List<MissingIngredient> MissingIngredients = new();
    public List<int> MissingStations = new();
    public List<string> MissingConditions = new();
}

public record CraftResult(bool Ok, int Crafted, string Reason);

/// <summary>Recipe evaluation and crafting rules, independent of the game classes.</summary>
public static class RecipeLogic
{
    public static string GraveyardLabel => $"Graveyard (install {StorageDefs.GraveyardRequired} gravestones)";

    public static IngredientPlan PlanIngredients(RecipeDesc desc, Func<int, int> count, int times = 1)
    {
        var left = new Dictionary<int, int>();
        int Stock(int t)
        {
            if (!left.TryGetValue(t, out int v)) left[t] = v = Math.Max(0, count(t));
            return v;
        }

        var plan = new Dictionary<int, int>();
        var order = new List<int>();
        var result = new IngredientPlan();

        foreach (var ing in desc.Ingredients)
        {
            int need = ing.Stack * times;
            int remaining = need;
            int have = 0;
            foreach (int t in ing.Types) have += Stock(t);

            foreach (int t in ing.Types.OrderByDescending(Stock).ToList())
            {
                if (remaining <= 0) break;
                int take = Math.Min(Stock(t), remaining);
                if (take <= 0) continue;
                left[t] = Stock(t) - take;
                if (!plan.ContainsKey(t)) { plan[t] = 0; order.Add(t); }
                plan[t] += take;
                remaining -= take;
            }
            if (remaining > 0) result.Missing.Add(new MissingIngredient(ing.Types, need, Math.Min(have, need)));
        }

        result.Ok = result.Missing.Count == 0;
        result.Plan = order.Select(t => new PlanStep(t, plan[t])).ToList();
        return result;
    }

    public static List<int> MissingStations(RecipeDesc desc, RecipeCtx ctx)
        => desc.Stations.Where(t => !ctx.HasStation(t)).ToList();

    public static List<string> MissingConditions(RecipeDesc desc, RecipeCtx ctx)
    {
        var output = new List<string>();
        if (desc.NeedGraveyardOnly && !ctx.Graveyard) output.Add(GraveyardLabel);
        foreach (var c in desc.Conditions)
        {
            bool ok;
            try { ok = c.Test(); } catch { ok = false; }
            if (!ok) output.Add(c.Text);
        }
        return output;
    }

    public static RecipeEval Evaluate(RecipeDesc desc, RecipeCtx ctx)
    {
        var ing = PlanIngredients(desc, ctx.Count, 1);
        var stations = MissingStations(desc, ctx);
        var conditions = MissingConditions(desc, ctx);
        return new RecipeEval
        {
            Craftable = ing.Ok && stations.Count == 0 && conditions.Count == 0,
            Plan = ing.Plan,
            MissingIngredients = ing.Missing,
            MissingStations = stations,
            MissingConditions = conditions,
        };
    }

    public static int MaxCrafts(RecipeDesc desc, RecipeCtx ctx, int cap)
    {
        if (!Evaluate(desc, ctx).Craftable) return 0;
        int lo = 1, hi = Math.Max(1, cap);
        while (lo < hi)
        {
            int mid = (lo + hi + 1) / 2;
            if (PlanIngredients(desc, ctx.Count, mid).Ok) lo = mid; else hi = mid - 1;
        }
        return lo;
    }

    public static CraftResult Craft(RecipeDesc desc, RecipeCtx ctx, int times, IPools pools, Action<int, int> deliver)
    {
        times = Math.Max(1, times);
        var check = Evaluate(desc, ctx);
        if (check.MissingStations.Count > 0) return new(false, 0, "Station");
        if (check.MissingConditions.Count > 0) return new(false, 0, "Condition");

        var planned = PlanIngredients(desc, ctx.Count, times);
        if (!planned.Ok) return new(false, 0, "Ingredients");

        var taken = new List<PlanStep>();
        foreach (var step in planned.Plan)
        {
            int got = pools.Take(step.Type, step.Amount);
            if (got > 0) taken.Add(new PlanStep(step.Type, got));
            if (got < step.Amount)
            {
                foreach (var t in taken) pools.Give(t.Type, t.Amount);
                return new(false, 0, "Changed");
            }
        }

        deliver(desc.ResultType, desc.ResultStack * times);
        return new(true, times, null);
    }

    public static bool UsesItem(RecipeDesc desc, int type) => desc.Ingredients.Any(i => i.Types.Contains(type));

    public static RecipeDesc Prepare(RecipeDesc desc)
    {
        var seen = new HashSet<int>();
        bool simple = true;
        foreach (var ing in desc.Ingredients)
            foreach (int t in ing.Types)
                if (!seen.Add(t)) simple = false;
        desc.Simple = simple;
        return desc;
    }

    /// <summary>Fast path used for list colouring.</summary>
    public static bool IsCraftable(RecipeDesc desc, RecipeCtx ctx)
    {
        foreach (int t in desc.Stations) if (!ctx.HasStation(t)) return false;
        if (MissingConditions(desc, ctx).Count > 0) return false;

        if (!desc.Simple) return PlanIngredients(desc, ctx.Count, 1).Ok;

        foreach (var ing in desc.Ingredients)
        {
            int have = 0;
            foreach (int t in ing.Types)
            {
                have += ctx.Count(t);
                if (have >= ing.Stack) break;
            }
            if (have < ing.Stack) return false;
        }
        return true;
    }
}
