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

/// <summary>Layout: positions every widget for the current tab, applies the user's scale and offsets, and keeps parts on screen.</summary>
public partial class StorageUIState
{
    /// <summary>Every widget whose size is recorded by <see cref="Snapshot"/> and put back by <see cref="RestoreBase"/>.</summary>
    List<UIElement> AllElements()
    {
        var l = new List<UIElement>
        {
            tabStorage, tabCrafting, tabStations, recipeSlot, status, searchBox, clearBtn, recModeBtn, craftableBtn, shimmerBtn,
        };
        l.AddRange(chips);
        l.AddRange(new UIElement[] { storageGrid, invGrid, recipeGrid, detailPanel, stationGrid, craft1, craftMax });
        l.AddRange(batchBtns.Select(b => (UIElement)b.btn));
        l.AddRange(sortBtns.Select(b => (UIElement)b.btn));
        l.AddRange(new UIElement[] { dirBtn, lootAllBtn, depositAllBtn, stackBtn, takeBtn, refreshBtn, stationsHeader, stationsGrid });
        l.AddRange(new UIElement[] { coinGrid, ammoGrid, coinCap, ammoCap, vDeposit, vLoot, vQuick, vInvBtn, vDepositAll, vLootAll, vCraft });
        l.AddRange(vTabs);
        return l;
    }

    /// <summary>Remembers each widget's default size so scaling can always start from it.</summary>
    void Snapshot()
    {
        baseOf.Clear();
        foreach (var el in AllElements())
            baseOf[el] = (el.Width.Pixels, el.Width.Percent, el.Height.Pixels, el.Height.Percent);
    }

    /// <summary>Puts every widget back to its default size and scale before a layout pass.</summary>
    void RestoreBase()
    {
        foreach (var (el, b) in baseOf)
        {
            el.Width.Set(b.w, b.wp);
            el.Height.Set(b.h, b.hp);
            el.HAlign = 0;
            el.VAlign = 0;
            if (el is IScalable s) s.Ps = 1f;
            if (el is IconGrid g) { g.Ps = 1f; g.Cell = g.BaseCell; }
        }
        foreach (var b in textButtons) textPs[b] = 1f;
    }

    /// <summary>
    /// Lays out the whole screen for the current tab. Each pass resets to the defaults, places the widgets,
    /// applies the user's scales and offsets, then clamps parts back on screen. A second pass runs only when clamping moved something.
    /// </summary>
    public void LayoutTab()
    {
        StyleGrids();
        bool vanilla = UiScale.Vanilla;
        var size = UiScale.PanelSize;
        PartLayout pc = PanelCfg;
        float pw = Math.Max(MinPanelW, size.W + pc.Dw), ph = Math.Max(MinPanelH, size.H + pc.Dh);

        if (vanilla)
        {
            // Sized as a percentage of the screen area, so it is right even before the game has measured the screen (the first time the screen opens after joining).
            Panel.HAlign = 0;
            Panel.VAlign = 0;
            Panel.Left.Set(0, 0f);
            Panel.Top.Set(0, 0f);
            Panel.Width.Set(0, 1f);
            Panel.Height.Set(0, 1f);
            Panel.MaxWidth.Set(0, 1f);
            Panel.MaxHeight.Set(0, 1f);
            Panel.SetPadding(0);
        }
        else if (UiScale.FreeMode)
        {
            CalculatedStyle screen = GetDimensions();
            float k = UiScale.ActiveScale;
            float sw = (screen.Width > 0 ? screen.Width : Main.screenWidth) / k;
            float sh = (screen.Height > 0 ? screen.Height : Main.screenHeight) / k;
            pw = Math.Min(pw, sw * .98f);
            ph = Math.Min(ph, sh * .96f);
            if (vanilla) { pw = sw; ph = sh; }
            float pt = vanilla ? 0 : PanelTop;
            float left = (sw - pw) / 2;

            Panel.HAlign = 0;
            Panel.Left.Set(-(sw - sw * k) / 2, 0f);
            Panel.Top.Set(0, 0f);
            Panel.Width.Set(sw, 0f);
            Panel.Height.Set(sh, 0f);
            Panel.MaxWidth.Set(sw, 0f);
            Panel.MaxHeight.Set(sh, 0f);
            Panel.PaddingLeft = left;
            Panel.PaddingTop = pt;
            Panel.PaddingRight = Math.Max(0, sw - left - pw);
            Panel.PaddingBottom = Math.Max(0, sh - pt - ph);
        }
        else
        {
            Panel.HAlign = .5f;
            Panel.MaxWidth.Set(0, .98f);
            Panel.MaxHeight.Set(0, .96f);
            Panel.SetPadding(10);
            Panel.Width.Set(pw, 0f);
            Panel.Height.Set(ph, 0f);
            Panel.Left.Set(pc.Dx, 0f);
            Panel.Top.Set(PanelTop + pc.Dy, 0f);
        }

        bool hidden = UiScale.HidePanel;
        storageGrid.HideEmptySlots = hidden && !vanilla;
        Panel.BackgroundColor = hidden ? Color.Transparent : Pal.Panel;
        Panel.BorderColor = hidden ? Color.Transparent : Color.Black;

        for (int pass = 0; pass < 2; pass++)
        {
            RestoreBase();
            LayoutBase();
            EditorChrome();
            ApplyParts();
            if (!ClampParts()) break;
        }
    }

    /// <summary>Shows or hides the Edit and Reset buttons and the edit overlay.</summary>
    void EditorChrome()
    {
        if (UiScale.Vanilla)
        {
            // The vanilla layout cannot be edited.
            EditMode = false;
            Has(editBtn, false);
            Has(resetBtn, false);
            Has(overlay, false);
            return;
        }
        if (UiScale.Vanilla)
        {
            Place(editBtn, -8, 196, hAlign: 1f);
            Place(resetBtn, -8, 236, hAlign: 1f);
        }
        else
        {
            Place(editBtn, -46, 0, hAlign: 1f);
            Place(resetBtn, -112, 0, hAlign: 1f);
        }
        Has(editBtn, true);
        Has(resetBtn, EditMode);
        Has(overlay, EditMode);
    }

    /// <summary>Places every widget of the current tab at its default position, before any user changes.</summary>
    void LayoutBase()
    {
        bool crafting = Tab == "crafting";

        var all = new List<UIElement> { tabStorage, tabCrafting, tabStations, recipeSlot, stationsGrid, stationsHeader, closeBtn, dirBtn,
            searchBox, clearBtn, recModeBtn, craftableBtn, shimmerBtn };
        all.AddRange(sortBtns.Select(b => (UIElement)b.btn));
        all.AddRange(chips);
        all.AddRange(new UIElement[] { storageGrid, invGrid, recipeGrid, detailPanel, stationGrid, craft1, craftMax });
        all.AddRange(batchBtns.Select(b => (UIElement)b.btn));
        all.AddRange(new UIElement[] { status, lootAllBtn, depositAllBtn, stackBtn, takeBtn, refreshBtn, keyboard, editBtn, resetBtn, overlay });
        all.AddRange(new UIElement[] { coinGrid, ammoGrid, coinCap, ammoCap, vDeposit, vLoot, vQuick, vInvBtn, vDepositAll, vLootAll, vCraft });
        all.AddRange(vTabs);
        foreach (var el in all) Has(el, false);

        if (UiScale.Vanilla)
        {
            LayoutVanilla();
            return;
        }

        Place(tabStorage, 0, 0);
        Place(tabCrafting, 94, 0);
        Place(tabStations, 190, 0);
        Place(closeBtn, 0, 0, hAlign: 1f);

        if (Tab == "stations")
        {
            foreach (var el in new UIElement[] { tabStorage, tabCrafting, tabStations, closeBtn, status, refreshBtn, stationsHeader, stationsGrid, invGrid })
                Has(el, true);
            const float btn2 = 36;
            float trim = btn2 + 24 + 6;
            Place(stationsHeader, 0, 40);
            stationsHeader.Width.Set(0, 1f);
            stationsHeader.Height.Set(40, 0f);
            Box(stationsGrid, 0, 0, 86, -6, .6f, trim);
            Box(invGrid, 0, .6f, 86, 0, .4f, trim);
            Place(refreshBtn, 0, 0, 1f, 1f);
            status.Width.Set(0, 1f);
            Place(status, 0, -btn2, vAlign: 1f);
            UpdateLabels();
            Panel.Recalculate();
            return;
        }

        foreach (var el in new UIElement[] { tabStorage, tabCrafting, tabStations, recipeSlot, closeBtn, searchBox, clearBtn, status, refreshBtn })
            Has(el, true);

        Place(recipeSlot, 292, -2);

        // Row 1 (like Magic Storage): Deposit All and the search bar. Crafting swaps Deposit All for the recipe filters.
        const float ROW1 = 40, SORT_Y = 78, FILTER_Y = 101;
        float searchLeft;
        if (crafting)
        {
            Place(craftableBtn, 0, ROW1);
            Place(recModeBtn, 162, ROW1 + 2);
            searchLeft = 196;
        }
        else
        {
            Place(depositAllBtn, 0, ROW1);
            searchLeft = 134;
        }
        Place(searchBox, searchLeft, ROW1);
        searchBox.Width.Set(-(searchLeft + 68), 1f);
        Place(clearBtn, 0, ROW1, hAlign: 1f);

        float filterY = crafting ? SORT_Y : FILTER_Y;
        if (!crafting)
        {
            float sx = 0;
            foreach (var (_, btn) in sortBtns)
            {
                Place(btn, sx, SORT_Y);
                Has(btn, true);
                sx += IconChoice.Size + 1;
            }
            Place(dirBtn, sx + 6, SORT_Y);
            Has(dirBtn, true);
        }

        float x = 0;
        foreach (var chip in chips)
        {
            Place(chip, x, filterY);
            x += IconChoice.Size + 1;
            Has(chip, true);
        }

        const float BTN = 36, STAT = 24;
        status.Height.Set(STAT, 0f);

        if (crafting)
        {
            Place(shimmerBtn, 0, filterY, hAlign: 1f);
            foreach (var el in new UIElement[] { recModeBtn, craftableBtn, shimmerBtn, recipeGrid, detailPanel, stationGrid, craft1, craftMax })
                Has(el, true);
            foreach (var b in batchBtns) Has(b.btn, true);

            Box(recipeGrid, 0, 0, 108, -6, .46f, BTN);
            Box(detailPanel, 0, .46f, 108, 0, .54f, BTN * 3 + 6);
            stationGrid.Left.Set(0, .46f);
            stationGrid.Width.Set(0, .54f);
            stationGrid.Height.Set(30, 0f);
            stationGrid.VAlign = 1f;
            stationGrid.Top.Set(-BTN * 2 - 2, 0f);

            float bx = 0;
            foreach (var (_, btn) in batchBtns)
            {
                Place(btn, 0, -BTN, vAlign: 1f);
                btn.Left.Set(bx, .46f);
                bx += btn.Width.Pixels + 4;
            }
            bx = 0;
            foreach (var b in new[] { craft1, craftMax })
            {
                Place(b, 0, 0, vAlign: 1f);
                b.Left.Set(bx, .46f);
                bx += b.Width.Pixels + 6;
            }
            Place(refreshBtn, 0, 0, 1f, 1f);
            status.Width.Set(-6, .46f);
            Place(status, 0, 0, vAlign: 1f);
        }
        else
        {
            foreach (var el in new UIElement[] { storageGrid, invGrid, lootAllBtn, depositAllBtn, stackBtn, takeBtn })
                Has(el, true);
            float trim = BTN + STAT + 6;
            Box(storageGrid, 0, 0, 132, -6, .6f, trim);
            Box(invGrid, 0, .6f, 132, 0, .4f, trim);

            float fx = 0;
            foreach (UIElement b in new UIElement[] { lootAllBtn, stackBtn, takeBtn })
            {
                Place(b, fx, 0, vAlign: 1f);
                fx += b.Width.Pixels + 6;
            }
            Place(refreshBtn, 0, 0, 1f, 1f);
            status.Width.Set(0, 1f);
            Place(status, 0, -BTN, vAlign: 1f);
        }

        if (KeyboardOpen) Has(keyboard, true);
        UpdateLabels();
        Panel.Recalculate();
    }


    // Vanilla layout: measurements taken from the game's own chest and crafting screens (slot 52 px, 1 px gap).

    // The screenshots the layout was measured from are in screen pixels, and one UI unit is about 1.32 of them (Main.UIScale reports 1 here),
    // so the pixel measurements are converted to UI units with K.
    // The screen area starts 62 px in from the left edge, which is why the inventory column starts at 115 - 62 = 53 px.
    const float VTop = 2, VStoreScroll = 8, TabW = 80;
    const int VCols = 8, VRows = 5, VInvCols = 10;
    const float K = 1f / 1.32f;
    static float VSlot => 53 * K;
    static float VLeft => 53 * K;
    static float VRowY => 275 * K;
    // Measured on the game's own chest screen: the red grid's left edge is 486 px and the tab column's right edge 8 px from the right edge of the screen area.
    static float VRightMargin => 486 * K - VStoreW;

    // Icon tabs on the right (46 px squares in the game), the big Deposit / Loot buttons (60 px) and the small icon buttons (43 px).
    const float VTabSize = 46 * K, VBigBtn = 60 * K, VSmallBtn = 43 * K;
    // The tab column sits just right of the storage grid and its scroll strip.
    static float VTabRight => 8 * K;
    // Coins and ammo: 42 px slots on a 50.7 px pitch, measured from the game's inventory.
    // The game's trash slot (596 px) is where the selected-item slot goes.
    static float VTrashX => (596 - 62) * K;
    static float VCoinCell => 50.7f * K;
    static float VCoinGap => 8.7f * K;

    /// <summary>The layout key of the current tab. The vanilla layout keeps its own saved positions.</summary>
    string LayoutKey => UiScale.Vanilla ? "v-" + Tab : Tab;

    static float VStoreW => VCols * VSlot + VStoreScroll;
    static float VGridH => VRows * VSlot;

    /// <summary>Sets every grid's cell size and look for the current layout: tight vanilla slots (blue inventory, red chest) or the original spacing.</summary>
    void StyleGrids()
    {
        bool v = UiScale.Vanilla;
        foreach (var (g, cell, chest) in new[] { (storageGrid, 48f, true), (recipeGrid, 48f, false), (stationsGrid, 48f, true), (invGrid, 44f, false) })
        {
            if (g == null) continue;
            g.BaseCell = v ? VSlot : cell;
            g.Cell = g.BaseCell;
            g.Gap = v ? Math.Max(1f, K) : 4;
            g.SlotTint = null;
            g.ChestSlots = v && chest;
            g.Backdrop = !v && (g == invGrid || g == stationsGrid);
            g.ScrollW = 20;
        }
        foreach (var g in new[] { coinGrid, ammoGrid })
        {
            if (g == null) continue;
            g.BaseCell = v ? VCoinCell : 40f;
            g.Cell = g.BaseCell;
            g.Gap = v ? VCoinGap : 4;
            g.SlotTint = null;
            g.ChestSlots = false;
            g.Backdrop = false;
            g.ScrollW = 0;
        }
    }

    /// <summary>Places an element so its left edge is <paramref name="sx"/> pixels from the left edge of the right-hand grid.</summary>
    static void RPlace(UIElement el, float sx, float top, float? width = null)
    {
        float w = width ?? el.Width.Pixels;
        el.HAlign = 1f;
        el.Left.Set(-(VRightMargin + VStoreW) + sx + w, 0f);
        el.Top.Set(top, 0f);
    }

    static void VGrid(IconGrid g, bool right, int cols, float scrollW)
    {
        g.ScrollW = scrollW;
        g.Width.Set(cols * VSlot + scrollW, 0f);
        g.Height.Set(VGridH, 0f);
        if (right) RPlace(g, 0, VTop);
        else Place(g, VLeft, VTop);
    }

    /// <summary>Lays out a row of small icon buttons on the right side, wrapping at the grid width. Returns the y of the next free row.</summary>
    float RIconRow(IEnumerable<UIElement> els, float y)
    {
        float sx = 0;
        foreach (var el in els)
        {
            if (sx + IconChoice.Size > VStoreW) { sx = 0; y += IconChoice.Size + 2; }
            RPlace(el, sx, y, IconChoice.Size);
            Has(el, true);
            sx += IconChoice.Size + 1;
        }
        return y + IconChoice.Size + 4;
    }

    /// <summary>Puts the coin and ammo columns (with their captions) beside the inventory, where the game draws them.</summary>
    void PlaceCoinsAndAmmo()
    {
        float h = 4 * VCoinCell;
        float w = VCoinCell;
        // Slot positions measured in screen pixels (the screen area starts 62 px in), minus half the gap the grid adds around each slot.
        float coinLeft = (655 - 62) * K - VCoinGap / 2, ammoLeft = (708 - 62) * K - VCoinGap / 2;
        float top = 63 * K - VCoinGap / 2;

        foreach (var (g, left, cap) in new[] { (coinGrid, coinLeft, coinCap), (ammoGrid, ammoLeft, ammoCap) })
        {
            g.Width.Set(w + 1, 0f);
            g.Height.Set(h + 1, 0f);
            Place(g, left, top);
            Has(g, true);
            cap.Width.Set(w, 0f);
            Place(cap, left, top - 17);
            Has(cap, true);
        }
    }

    void LayoutVanilla()
    {
        bool crafting = Tab == "crafting", stations = Tab == "stations";

        // Icon tabs stacked on the right edge, like the chest and equipment icons next to the game's chest.
        Place(vInvBtn, 0, 4);
        Has(vInvBtn, true);
        float ty = 4;
        foreach (var t in vTabs)
        {
            t.HAlign = 1f;
            t.Left.Set(-VTabRight, 0f);
            t.Top.Set(ty, 0f);
            Has(t, true);
            ty += VTabSize + 5;
        }
        closeBtn.HAlign = 1f;
        closeBtn.Left.Set(-(VTabRight - 3), 0f);
        closeBtn.Top.Set(ty + 4, 0f);
        Has(closeBtn, true);
        Has(status, true);
        Has(refreshBtn, true);
        status.Width.Set(VInvCols * VSlot, 0f);
        status.Height.Set(24, 0f);

        if (stations)
        {
            Has(stationsHeader, true);
            Has(stationsGrid, true);
            Has(invGrid, true);
            VGrid(invGrid, false, VInvCols, 0);
            PlaceCoinsAndAmmo();
            VGrid(stationsGrid, true, VCols, VStoreScroll);
            Place(stationsHeader, VLeft, VRowY);
            stationsHeader.Width.Set(VInvCols * VSlot, 0f);
            stationsHeader.Height.Set(40, 0f);
            Place(status, VLeft, VRowY + 44);
            RPlace(refreshBtn, 0, VRowY);
        }
        else if (crafting)
        {
            foreach (var el in new UIElement[] { recipeSlot, searchBox, clearBtn, craftableBtn, recModeBtn, shimmerBtn, recipeGrid, invGrid, stationGrid, vCraft, craftMax })
                Has(el, true);

            // Left: your inventory stays on screen while crafting. The ingredients of a recipe show as a tooltip when it is tapped (see DrawRecipeTip).
            // The batch buttons (-100 ... +100) are left out of this layout; the Craft button crafts one.
            VGrid(invGrid, false, VInvCols, 0);
            PlaceCoinsAndAmmo();

            // The big Craft button takes the Loot button's place under the recipes on the right.
            RPlace(vCraft, (1408 - 1002) * K, VRowY);
            Place(craftMax, 4, VRowY + 4);
            Place(refreshBtn, 4 + craftMax.Width.Pixels + 6, VRowY + 4);
            Place(recipeSlot, VTrashX, VRowY);
            stationGrid.Width.Set(VInvCols * VSlot, 0f);
            stationGrid.Height.Set(30, 0f);
            Place(stationGrid, VLeft, VRowY + VBigBtn + 8);
            Place(status, VLeft, VRowY + VBigBtn + 44);

            // Right: recipes with the search and filters underneath.
            VGrid(recipeGrid, true, VCols, VStoreScroll);
            float rowW = (1402 - 1002) * K;   // the search row stops short of the Craft button
            searchBox.Width.Set(rowW - clearBtn.Width.Pixels - 6, 0f);
            RPlace(searchBox, 0, VRowY);
            RPlace(clearBtn, rowW - clearBtn.Width.Pixels, VRowY);
            RPlace(craftableBtn, 0, VRowY + 40);
            RPlace(recModeBtn, 162, VRowY + 42);
            RPlace(shimmerBtn, 196, VRowY + 40);
            RIconRow(chips, VRowY + 80);
        }
        else
        {
            foreach (var el in new UIElement[] { recipeSlot, searchBox, clearBtn, storageGrid, invGrid, vDeposit, vQuick, vLoot, vDepositAll, vLootAll, takeBtn, dirBtn })
                Has(el, true);
            foreach (var (_, btn) in sortBtns) Has(btn, true);

            // The inventory is the game's own: 10 x 5 slots with the hotbar on top, coins and ammo in their own columns, chest slots on the right.
            VGrid(invGrid, false, VInvCols, 0);
            VGrid(storageGrid, true, VCols, VStoreScroll);
            PlaceCoinsAndAmmo();

            // Under the inventory, like the game's chest screen: the big Deposit button, then quick stack, then the search bar.
            Place(vDeposit, 4, VRowY);
            Place(vQuick, (143 - 62) * K, VRowY);
            Place(vDepositAll, (196 - 62) * K, VRowY);
            Place(recipeSlot, VTrashX, VRowY);

            float srow = VRowY + VBigBtn + 6;
            Place(searchBox, VLeft, srow);
            searchBox.Width.Set(VInvCols * VSlot - 68, 0f);
            Place(clearBtn, VLeft + VInvCols * VSlot - 62, srow);
            Place(status, VLeft, srow + 38);

            // Under the storage: take amount and refresh on the left, the big Loot button at the right, then sort and filter icons.
            RPlace(takeBtn, 0, VRowY + 2);
            RPlace(refreshBtn, takeBtn.Width.Pixels + 6, VRowY + 2);
            RPlace(vLoot, (1408 - 1002) * K, VRowY);
            RPlace(vLootAll, (1353 - 1002) * K, VRowY);
            float sx = 0, sy = srow;
            foreach (var (_, btn) in sortBtns)
            {
                RPlace(btn, sx, sy, IconChoice.Size);
                sx += IconChoice.Size + 1;
            }
            RPlace(dirBtn, sx + 6, sy, IconChoice.Size);
            RIconRow(chips, sy + IconChoice.Size + 4);
        }

        if (KeyboardOpen) Has(keyboard, true);
        UpdateLabels();
        Panel.Recalculate();
    }

    public class PartRect
    {
        public float X, Y, W, H;
        public string Label, Group;
        public bool Box;
        public List<UIElement> Els = new();
    }

    public class PartHit
    {
        public string Id;
        public bool Box, Handle;
        public float X, Y, W, H;
    }

    class Part
    {
        public string Id, Label, Group;
        public bool Box;
        public UIElement[] Els;
    }

    /// <summary>Lists the parts of the current tab: the units edit mode can move, plus the group whose scale slider applies to them.</summary>
    List<Part> BuildParts()
    {
        var p = new List<Part>();
        void Add(string id, string label, bool box, string group, params UIElement[] els)
            => p.Add(new Part { Id = id, Label = label, Box = box, Group = group, Els = els });

        Add("vinv", "Inventory button", false, "tabs", vInvBtn);
        for (int i = 0; i < vTabs.Length; i++) Add("vtab" + i, "Tab", false, "tabs", vTabs[i]);
        Add("tabStorage", "Storage", false, "tabs", tabStorage);
        Add("tabCrafting", "Crafting", false, "tabs", tabCrafting);
        Add("tabStations", "Stations", false, "tabs", tabStations);
        Add("status", "Status", false, "status", status);

        if (Tab == "stations")
        {
            Add("header", "Header", true, null, stationsHeader);
            Add("stations", "Stations", true, null, stationsGrid);
            Add("inventory", "Inventory", true, null, invGrid);
            Add("coins", "Coins", true, null, coinGrid);
            Add("ammo", "Ammo", true, null, ammoGrid);
            Add("refresh", "Refresh", false, "actions", refreshBtn);
            return p;
        }

        Add("searchBox", "Search", false, "search", searchBox);
        Add("clearBtn", "Clear", false, "search", clearBtn);
        Add("recipeSlot", "Item slot", false, "slot", recipeSlot);
        if (Tab == "crafting")
        {
            Add("recMode", "Search mode", false, "search", recModeBtn);
            Add("craftable", "Craftable", false, "search", craftableBtn);
            Add("shimmer", "Shimmer", false, "chips", shimmerBtn);
        }
        foreach (var chip in chips) Add("chip_" + chip.Name, chip.Name, false, "chips", chip);

        if (Tab == "crafting")
        {
            Add("recipes", "Recipes", true, null, recipeGrid);
            Add("detail", "Details", true, null, detailPanel);
            Add("inventory", "Inventory", true, null, invGrid);
            Add("coins", "Coins", true, null, coinGrid);
            Add("ammo", "Ammo", true, null, ammoGrid);
            Add("stationList", "Stations", false, "craft", stationGrid);
            Add("vcraft", "Craft", false, "craft", vCraft);
            Add("craft1", "Craft x1", false, "craft", craft1);
            Add("craftMax", "Craft max", false, "craft", craftMax);
            foreach (var (delta, btn) in batchBtns)
                Add("batch_" + delta, delta == 0 ? "Batch" : (delta > 0 ? "+" : "") + delta, false, "craft", btn);
            Add("refresh", "Refresh", false, "actions", refreshBtn);
        }
        else
        {
            foreach (var (key, btn) in sortBtns) Add("sort_" + key, "Sort " + key, false, "sort", btn);
            Add("dir", "Order", false, "sort", dirBtn);
            Add("deposit", "Deposit all", false, "actions", depositAllBtn);
            Add("items", "Storage", true, null, storageGrid);
            Add("inventory", "Inventory", true, null, invGrid);
            Add("coins", "Coins", true, null, coinGrid);
            Add("ammo", "Ammo", true, null, ammoGrid);
            Add("vdeposit", "Deposit", false, "actions", vDeposit);
            Add("vquick", "Quick stack", false, "actions", vQuick);
            Add("vloot", "Loot", false, "actions", vLoot);
            Add("vdepositall", "Deposit all", false, "actions", vDepositAll);
            Add("vlootall", "Loot all", false, "actions", vLootAll);
            Add("loot", "Take all", false, "actions", lootAllBtn);
            Add("stack", "Stack", false, "actions", stackBtn);
            Add("take", "Take", false, "actions", takeBtn);
            Add("refresh", "Refresh", false, "actions", refreshBtn);
        }
        return p;
    }

    /// <summary>
    /// Applies the config scale sliders and each part's dragged offset/size on top of the base layout.
    /// Scale parts scale around their group's outer corner; box parts (grids, panels) move and resize.
    /// </summary>
    void ApplyParts()
    {
        Panel.Recalculate();
        CalculatedStyle inner = Panel.GetInnerDimensions();
        var parts = BuildParts();
        PartRects.Clear();

        var bounds = new Dictionary<string, (float x0, float y0, float x1, float y1)>();
        foreach (var part in parts.Where(x => !x.Box))
        {
            string g = part.Group ?? part.Id;
            foreach (var e in part.Els.Where(attached.Contains))
            {
                CalculatedStyle d = e.GetDimensions();
                bounds[g] = bounds.TryGetValue(g, out var q)
                    ? (Math.Min(q.x0, d.X), Math.Min(q.y0, d.Y), Math.Max(q.x1, d.X + d.Width), Math.Max(q.y1, d.Y + d.Height))
                    : (d.X, d.Y, d.X + d.Width, d.Y + d.Height);
            }
        }
        var anchors = bounds.ToDictionary(kv => kv.Key, kv => (
            ax: (kv.Value.x0 + kv.Value.x1) / 2 > inner.X + inner.Width / 2 ? kv.Value.x1 : kv.Value.x0,
            ay: (kv.Value.y0 + kv.Value.y1) / 2 > inner.Y + inner.Height / 2 ? kv.Value.y1 : kv.Value.y0));

        foreach (var part in parts)
        {
            var els = part.Els.Where(attached.Contains).ToList();
            if (els.Count == 0) continue;

            PartLayout cfg = LayoutStore.Part(LayoutKey, part.Id);
            string g = part.Group ?? part.Id;
            float gs = part.Box ? 1f : UiScale.PartScale(Tab, g);
            float own = part.Box ? 1f : cfg.Scale;
            float s = gs * own;
            bool unchanged = cfg.Dx == 0 && cfg.Dy == 0 && !(part.Box && (cfg.Dw != 0 || cfg.Dh != 0)) && Math.Abs(s - 1f) < .001f;
            if (unchanged) continue;

            var rects = els.Select(e => (e, d: e.GetDimensions())).ToList();
            foreach (var (e, d) in rects)
            {
                float nx, ny, nw, nh;
                if (part.Box)
                {
                    nx = d.X + cfg.Dx; ny = d.Y + cfg.Dy;
                    nw = Math.Max(60, d.Width + cfg.Dw); nh = Math.Max(60, d.Height + cfg.Dh);
                }
                else
                {
                    var a = anchors[g];
                    nx = a.ax + cfg.Dx + (d.X - a.ax) * gs;
                    ny = a.ay + cfg.Dy + (d.Y - a.ay) * gs;
                    nw = d.Width * s; nh = d.Height * s;
                }
                e.HAlign = 0;
                e.VAlign = 0;
                e.Left.Set(nx - inner.X, 0f);
                e.Top.Set(ny - inner.Y, 0f);
                e.Width.Set(nw, 0f);
                e.Height.Set(nh, 0f);
                if (e is IScalable sc) sc.Ps = s;
                if (e is IconGrid ig) { ig.Ps = s; ig.Cell = Math.Max(10, ig.BaseCell * s); }
                if (e is UITextPanel<string> tp && textPs.ContainsKey(tp)) textPs[tp] = s;
            }
        }
        Panel.Recalculate();

        foreach (var part in parts)
        {
            var els = part.Els.Where(attached.Contains).ToList();
            if (els.Count == 0) continue;
            float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f;
            foreach (var e in els)
            {
                CalculatedStyle d = e.GetDimensions();
                x0 = Math.Min(x0, d.X); y0 = Math.Min(y0, d.Y);
                x1 = Math.Max(x1, d.X + d.Width); y1 = Math.Max(y1, d.Y + d.Height);
            }
            PartRects[part.Id] = new PartRect { X = x0, Y = y0, W = x1 - x0, H = y1 - y0, Label = part.Label, Box = part.Box, Group = part.Group, Els = els };
        }

        CalculatedStyle m = Bounds();
        Inner = (m.X, m.Y, m.Width, m.Height);

        foreach (var b in new[] { tabStorage, tabCrafting, tabStations, clearBtn, craftableBtn, shimmerBtn, craft1, craftMax, takeBtn, refreshBtn, lootAllBtn, depositAllBtn, stackBtn }.Concat(batchBtns.Select(x => x.btn)))
            SetBtn(b, b.Text);
    }

    /// <summary>Pushes any moved/scaled part back inside the panel. Returns true when a part had to move.</summary>
    CalculatedStyle Bounds() => UiScale.FreeMode ? Panel.GetDimensions() : Panel.GetInnerDimensions();

    /// <summary>True when the point is over the interface, so the game should ignore it.</summary>
    public bool OverUi(float x, float y)
    {
        if (!UiScale.FreeMode) return Panel.ContainsPoint(new Vector2(x, y));
        return InputRegions().Any(r => x >= r.X && x < r.X + r.W && y >= r.Y && y < r.Y + r.H);
    }

    /// <summary>The screen areas that belong to the interface: the whole panel normally, only the visible parts in free mode.</summary>
    public List<(float X, float Y, float W, float H)> InputRegions()
    {
        var list = new List<(float, float, float, float)>();
        if (!UiScale.FreeMode)
        {
            CalculatedStyle d = Panel.GetDimensions();
            list.Add((d.X, d.Y, d.Width, d.Height));
            return list;
        }

        if (EditMode)
        {
            CalculatedStyle d = Panel.GetDimensions();
            list.Add((d.X, d.Y, d.Width, d.Height));
            return list;
        }

        foreach (var r in PartRects.Values) list.Add((r.X, r.Y, r.W, r.H));
        foreach (var el in new UIElement[] { closeBtn, editBtn, keyboard })
            if (attached.Contains(el))
            {
                CalculatedStyle d = el.GetDimensions();
                list.Add((d.X, d.Y, d.Width, d.Height));
            }
        return list;
    }

    bool ClampParts()
    {
        CalculatedStyle m = Bounds();
        float L = m.X, T = m.Y, R = m.X + m.Width, B = m.Y + m.Height;
        bool moved = false;

        foreach (var (id, r) in PartRects)
        {
            PartLayout cfg = LayoutStore.Part(LayoutKey, id);
            if (!(cfg.Dx != 0 || cfg.Dy != 0 || Math.Abs(cfg.Scale - 1f) > .001f || Math.Abs(UiScale.PartScale(Tab, r.Group ?? id) - 1f) > .001f)) continue;

            float fx = 0, fy = 0;
            if (r.W >= m.Width || r.X < L) fx = L - r.X; else if (r.X + r.W > R) fx = R - (r.X + r.W);
            if (r.H >= m.Height || r.Y < T) fy = T - r.Y; else if (r.Y + r.H > B) fy = B - (r.Y + r.H);
            int ix = (int)Math.Round(fx), iy = (int)Math.Round(fy);
            if (ix != 0 || iy != 0) { cfg.Dx += ix; cfg.Dy += iy; moved = true; }
        }
        return moved;
    }
}
