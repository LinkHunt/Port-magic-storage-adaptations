using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using UnifiedStorage.Common.Game;
using UnifiedStorage.Common.Storage;
using UnifiedStorage.Common.Systems;
using UnifiedStorage.Content.Items;

namespace UnifiedStorage.Common.UI;

/// <summary>Session state: opening the screen, tabs, search keyboard, filters, status text and rebuilding the lists.</summary>
public partial class StorageUIState
{
    /// <summary>Opens the screen on a network and tab, and resets all temporary state.</summary>
    public void Show(ResolvedNetwork session, string tab, bool remote)
    {
        CancelHold();
        selInvSlot = -1;
        selStoreType = 0;
        if (UiScale.Vanilla && !takeInit) { takeInit = true; takeMode = TakeModes.Length - 1; }
        scaleWarned = false;
        EditMode = false;
        SetBtn(editBtn, "Edit");
        if (UiScale.Scale < .999f && !UiScale.ScaleSupported) Flash("UI scaling failed: " + UiScale.ScaleProblem, "bad");

        Session = session;
        Remote = remote;
        Tab = tab == "crafting" && session.HasCrafting ? "crafting" : "storage";
        if (tab == "crafting" && !session.HasCrafting) Flash("No Storage Crafting Interface is connected.", "warn");

        KeyboardOpen = false;
        CloseKeyboards();
        NativeKeyboard.UsedThisSession = false;
        Selected = null;
        Detail = null;
        OnlyItemType = 0;
        frame = 0;
        lastSig = "";
        combinedType = ModContent.ItemType<CombinedCraftingStation>();
        blocked = StorageBlocked.Types();

        LayoutTab();
        Refresh(true);
        storageGrid.ResetScroll();
        recipeGrid.ResetScroll();
        invGrid.ResetScroll();
    }

    public void SetSession(ResolvedNetwork session) => Session = session;

    /// <summary>Switches tab. Crafting needs a Storage Crafting Interface on the network.</summary>
    public void SetTab(string tab)
    {
        CancelHold();
        if (tab == "crafting" && !(Session != null && Session.HasCrafting))
        {
            Flash("Connect a Storage Crafting Interface to craft.", "warn");
            return;
        }
        if (tab == "stations")
        {
            KeyboardOpen = false;
            CloseKeyboards();
            selectedStation = null;
        }
        Tab = tab;
        selInvSlot = -1;
        selStoreType = 0;
        LayoutTab();
        Refresh(true);
    }

    public void CloseKeyboards()
    {
        NativeKeyboard.ForceClose();
        NativeOpen = false;
    }

    /// <summary>Toggles typing in the search box: the native keyboard if available, otherwise the on-screen one.</summary>
    public void FocusSearch()
    {
        if (KeyboardOpen) { SetKeyboard(false); return; }
        if (NativeOpen) { NativeKeyboard.ForceClose(); NativeOpen = false; return; }
        if (NativeKeyboard.Open(Query, SearchArea())) { NativeOpen = true; return; }
        SetKeyboard(true);
    }

    /// <summary>The search box in screen pixels, handed to the game as the position of the text field.</summary>
    Rectangle SearchArea()
    {
        try
        {
            var r = UiScale.ToScreenRect(searchBox.GetDimensions(), UiScale.ActiveScale);
            float k = Main.UIScale;
            return new Rectangle((int)(r.X * k), (int)(r.Y * k), (int)(r.Width * k), (int)(r.Height * k));
        }
        catch { return default; }
    }

    void SetKeyboard(bool on)
    {
        KeyboardOpen = on;
        Has(keyboard, on);
        Panel.Recalculate();
    }

    void TypeKey(string ch)
    {
        if (ch == "<") Query = Query.Length > 0 ? Query.Substring(0, Query.Length - 1) : "";
        else if (Query.Length < 40) Query += ch;
        Rebuild(true);
    }

    void SetSort(string key)
    {
        sort = key;
        Rebuild();
    }

    /// <summary>The line for the status bar, by priority: held item hint, temporary message, edit hint, error, then network totals.</summary>
    public UiMessage StatusText()
    {
        var held = HeldItem.Current;
        if (held != null) return new UiMessage(HoldHint(held), "accent", 0);
        if (message != null && Environment.TickCount64 < message.Until) return message;
        if (EditMode) return new UiMessage("Editing the " + Tab + " tab: drag a part to move it, its corner square to resize it, empty space to move the whole window.", "accent", 0);

        var s = Session;
        if (failure != null) return new UiMessage(failure, "bad", 0);
        if (s == null || !s.Valid) return new UiMessage(ErrorText(), "bad", 0);

        string where = Remote ? " (remote)" : "";
        string extra = s.Truncated ? "  Network too large: part ignored" : "";
        return new UiMessage($"Items: {s.Group.Used}/{s.Group.Capacity}{where}{extra}", "text", 0);
    }

    string ErrorText()
    {
        var s = Session;
        if (s == null) return "No network";
        return s.Error switch
        {
            "MultipleHearts" => "More than one Storage Heart is connected. Remove the extra one.",
            "NoHeart" => "No Storage Heart connected. Place one touching this block.",
            _ => "This storage network cannot be used right now.",
        };
    }

    /// <summary>Refreshes the text of buttons that show a setting.</summary>
    void UpdateLabels()
    {
        dirBtn.Glyph = ascending ? "up" : "down";
        SetBtn(stackBtn, StackMode.IsSimilar ? "Similar Stack" : "Quick Stack");
        SetBtn(takeBtn, "Take: " + TakeModes[takeMode]);
        SetBtn(craftableBtn, "Craftable only: " + (onlyCraftable ? "On" : "Off"));
        SetBtn(shimmerBtn, "Shimmer: " + (shimmerMode == 0 ? "Off" : shimmerMode == 1 ? "On" : "Only"));
        SetBtn(craft1, "Craft x" + Batch);
        SetBtn(batchLabel, "x" + Batch);
    }

    /// <summary>Toggles a category filter. "All" clears every filter.</summary>
    public void PickCategory(string name)
    {
        var set = categories[Tab];
        if (name == "All") set.Clear();
        else if (!set.Remove(name)) set.Add(name);
        Flash("Categories: " + (set.Count > 0 ? string.Join(", ", set) : "All"), "accent");
        Rebuild(true);
    }

    public bool CategoryOn(string name) => name == "All" ? categories[Tab].Count == 0 : categories[Tab].Contains(name);

    public int NetworkCount(int[] types)
    {
        var s = Session;
        return s == null || !s.Valid ? 0 : types.Sum(t => s.Group.Count(t));
    }

    public int InvCount(int[] types)
    {
        if (inv == null) return 0;
        var entries = inv.Entries();
        return types.Sum(t => entries.Where(e => e.Type == t).Sum(e => e.Stack));
    }

    int BatchCap() => Selected != null ? Math.Max(1, 999 / Math.Max(1, Selected.ResultStack)) : 999;

    void AdjustBatch(int delta)
    {
        Batch = delta == 0 ? 1 : Math.Max(1, Math.Min(BatchCap(), Batch + delta));
        UpdateLabels();
    }

    public bool HasStation(int tile) => stationTiles.Contains(tile);

    /// <summary>Re-reads the network and inventory. Skipped when nothing changed unless <paramref name="force"/> is set.</summary>
    public void Refresh(bool force = false)
    {
        try { RefreshCore(force); }
        catch (Exception e)
        {
            failure = "Error: " + e.Message;
            Log.WarnOnce("refresh failed", e);
            Log.Info("refresh failed: " + e);
        }
    }

    /// <summary>Takes a fresh inventory snapshot, finds nearby stations and rebuilds the lists only when their signature changed.</summary>
    void RefreshCore(bool force)
    {
        var s = Session;
        Player player = Main.LocalPlayer;

        if (s == null || !s.Valid)
        {
            storageGrid.SetItems(new List<GridItem>());
            invGrid.SetItems(new List<GridItem>());
            coinGrid.SetItems(new List<GridItem>());
            ammoGrid.SetItems(new List<GridItem>());
            recipeGrid.SetItems(new List<GridItem>());
            stationsGrid.SetItems(new List<GridItem>());
            storageGrid.EmptyText = recipeGrid.EmptyText = ErrorText();
            return;
        }

        stationsGrid.EmptyText = "No stations installed.";
        storageGrid.EmptyText = "The network is empty.";
        recipeGrid.EmptyText = "No recipes match.";

        inv = new PlayerInventory(player, blocked);
        counter = Transfer.MakeCounter(s.Group, inv);

        var stations = new HashSet<int>(RecipeBook.NearbyStationTiles(player));
        foreach (int type in s.Heart.Stations)
            foreach (int t in RecipeBook.StationTilesOfItem(type, combinedType)) stations.Add(t);
        // Any station item stored in the network counts as a nearby station (no separate install needed).
        var storedTypes = s.Group.Entries().Select(e => e.Type).Distinct().ToList();
        foreach (int t in RecipeBook.StationTilesFromStoredItems(storedTypes, combinedType)) stations.Add(t);
        stationTiles = stations;
        RecipeBook.SetEnvironment(stations, s.Heart.Stations.Concat(storedTypes.Where(RecipeBook.IsEnvironmentItem)));

        string sig = string.Join("|", s.Group.Used, s.Group.Entries().Count,
            string.Join(",", stations.OrderBy(x => x)), s.Heart.Graves.Count, inv.Entries().Count, string.Join(",", s.Heart.Stations),
            UiScale.Vanilla ? InventorySignature(player) : "");
        if (!force && sig == lastSig) return;
        lastSig = sig;
        Rebuild(false);
    }

    /// <summary>A number that changes whenever any inventory slot (main, coins or ammo) holds something different. The vanilla layout shows slots in place, so moving an item must refresh it.</summary>
    static string InventorySignature(Player player)
    {
        unchecked
        {
            int h = 17;
            for (int i = 0; i <= 57; i++)
            {
                Item it = player.inventory[i];
                h = h * 31 + (it.type > 0 && it.stack > 0 ? it.type * 7 + it.stack : 0);
            }
            return h.ToString();
        }
    }

    /// <summary>The vanilla inventory: every slot stays where it is (empty ones included). Slots 0-49 fill the 10 x 5 grid, 50-53 are coins, 54-57 ammo.</summary>
    void FillVanillaInventory(List<InvEntry> entries)
    {
        var bySlot = new Dictionary<int, InvEntry>();
        foreach (var en in entries) bySlot[en.Slot] = en;

        List<GridItem> SlotRange(int first, int count)
        {
            var list = new List<GridItem>(count);
            for (int slot = first; slot < first + count; slot++)
            {
                if (bySlot.TryGetValue(slot, out var found))
                    list.Add(new GridItem { Type = found.Type, Prefix = found.Prefix, Stack = found.Stack, Slot = slot, Favorited = found.Favorited });
                else
                    list.Add(new GridItem { Type = 0, Stack = 0, Slot = slot });
            }
            return list;
        }

        invGrid.SetItems(SlotRange(0, 50));
        coinGrid.SetItems(SlotRange(50, 4));
        ammoGrid.SetItems(SlotRange(54, 4));
    }

    /// <summary>Rebuilds every list from the current data. Errors are shown in the status bar instead of crashing the screen.</summary>
    public void Rebuild(bool resetScroll = false)
    {
        try { RebuildCore(resetScroll); failure = null; }
        catch (Exception e)
        {
            failure = "Error: " + e.Message;
            storageGrid.EmptyText = failure;
            Log.WarnOnce("rebuild failed", e);
            Log.Info("rebuild failed: " + e);
        }
    }

    /// <summary>Filters and sorts the stored items, then rebuilds the stations and inventory grids.</summary>
    void RebuildCore(bool resetScroll)
    {
        var s = Session;
        if (s == null || !s.Valid) return;
        UpdateLabels();

        var list = Catalog.FilterSortItems(s.Group.Entries(), ItemMetaCache.Of, new ItemQuery
        {
            Query = queries["storage"], Categories = categories["storage"], Sort = sort, Ascending = ascending,
        });

        bool filtered = !string.IsNullOrEmpty(queries["storage"]) || categories["storage"].Count > 0;
        storageGrid.EmptyText = filtered ? "Nothing matches the search or filters." : "The network is empty.";
        storageGrid.EmptySlots = filtered ? 0 : Math.Max(0, s.Group.Capacity - s.Group.Used);
        storageGrid.SetItems(list.Select(e => new GridItem { Type = e.Type, Prefix = e.Prefix, Stack = e.Stack }).ToList());

        var invEntries = inv != null ? inv.Entries() : new List<InvEntry>();
        var graves = s.Heart.Graves.GroupBy(t => t).ToList();

        var stationItems = new List<GridItem>();
        for (int i = 0; i < s.Heart.Stations.Count; i++)
            stationItems.Add(new GridItem { Type = s.Heart.Stations[i], Stack = 1, Index = i, Tag = "s" + i, Selected = selectedStation == "s" + i });
        foreach (var g in graves)
            stationItems.Add(new GridItem { Type = g.Key, Stack = g.Count(), Tag = "g" + g.Key, Selected = selectedStation == "g" + g.Key });
        stationsGrid.SetItems(stationItems);

        if (UiScale.Vanilla) FillVanillaInventory(invEntries);
        else invGrid.SetItems(invEntries.Select(e => new GridItem { Type = e.Type, Prefix = e.Prefix, Stack = e.Stack, Slot = e.Slot, Favorited = e.Favorited }).ToList());

        if (Tab == "crafting") RebuildRecipes();
        if (resetScroll) { storageGrid.ResetScroll(); recipeGrid.ResetScroll(); }
    }

    RecipeCtx Ctx() => new() { Count = counter, HasStation = stationTiles.Contains, Graveyard = HasGraveyard() };

    bool HasGraveyard()
    {
        var s = Session;
        return s != null && s.Valid && s.Heart.Graves.Count >= StorageDefs.GraveyardRequired || RecipeBook.ExtraGraveyard || RecipeBook.PlayerInGraveyard();
    }

    /// <summary>Rebuilds the recipe list, the selected recipe's details and the installed stations.</summary>
    void RebuildRecipes()
    {
        var ctx = Ctx();
        var cache = new Dictionary<RecipeDesc, bool>();
        bool Craftable(RecipeDesc d)
        {
            if (d.Shimmer) return false;
            if (!cache.TryGetValue(d, out bool v)) cache[d] = v = RecipeLogic.IsCraftable(d, ctx);
            return v;
        }

        var source = shimmerMode == 0 ? RecipeBook.GetRecipes() : shimmerMode == 1 ? RecipeBook.GetAllRecipes() : RecipeBook.GetShimmerRecipes();
        if (Selected != null && Selected.Shimmer && shimmerMode == 0) Selected = null;
        else if (Selected != null && !Selected.Shimmer && shimmerMode == 2) Selected = null;

        var list = Catalog.FilterRecipes(source, ItemMetaCache.Of, Craftable, new RecipeQuery
        {
            Query = queries["crafting"], Mode = RecMode, Categories = categories["crafting"],
            OnlyCraftable = onlyCraftable, OnlyItemType = OnlyItemType,
        });

        recipeGrid.SetItems(list.Select(d => new GridItem
        {
            Type = d.ResultType, Stack = d.ResultStack, Tag = d,
            State = Craftable(d) ? "good" : "bad", Selected = d == Selected,
        }).ToList());

        Detail = Selected != null ? RecipeLogic.Evaluate(Selected, ctx) : null;

        var heart = Session.Heart;
        stationGrid.SetItems(heart.Stations.Select((t, i) => new GridItem { Type = t, Stack = 1, Index = i }).ToList());
    }
}
