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

public record UiMessage(string Text, string Tone, long Until);

/// <summary>The storage screen: storage, crafting and stations tabs.</summary>
public partial class StorageUIState : UIState, IUiHost
{
    static readonly string[][] KeyRows =
    {
        new[] { "1", "2", "3", "4", "5", "6", "7", "8", "9", "0" },
        new[] { "q", "w", "e", "r", "t", "y", "u", "i", "o", "p" },
        new[] { "a", "s", "d", "f", "g", "h", "j", "k", "l", "<" },
        new[] { "z", "x", "c", "v", "b", "n", "m", "@", "#", "-" },
    };

    static readonly string[] TakeModes = { "1", "10", "Stack" };

    // Owner and session

    public StorageSystem Host;
    public UIPanel Panel;
    public ResolvedNetwork Session;
    public string Tab = "storage";
    public bool Remote;

    // Search and keyboard

    public bool KeyboardOpen;
    public bool NativeOpen;

    readonly Dictionary<string, string> queries = new() { ["storage"] = "", ["crafting"] = "", ["stations"] = "" };

    readonly Dictionary<string, HashSet<string>> categories = new()
    {
        ["storage"] = new(), ["crafting"] = new(), ["stations"] = new(),
    };

    // Edit mode

    public bool EditMode;
    public readonly Dictionary<string, PartRect> PartRects = new();
    public (float X, float Y, float W, float H) Inner;

    UITextPanel<string> editBtn, resetBtn;
    EditOverlay overlay;

    // Display options

    string sort = "Type";
    bool ascending = true;
    int takeMode;
    bool takeInit;

    // Vanilla layout: tapping selects a slot, and the Deposit and Loot buttons act on the selection. -1 / 0 = nothing selected.
    static Item? coinGridRealItem(GridItem g)
    {
        if (g != null && g.Slot >= 0 && g.Slot <= 57) return Main.LocalPlayer.inventory[g.Slot];
        return null;
    }
    int selInvSlot = -1;
    int selStoreType, selStorePrefix;
    bool onlyCraftable;
    /// <summary>0 hides shimmer results, 1 lists them with the recipes, 2 lists only them.</summary>
    int shimmerMode;
    public string RecMode = "name";
    public int Batch = 1;
    public int OnlyItemType;

    // Selection and feedback

    string selectedStation;
    public RecipeDesc Selected;
    public RecipeEval Detail;
    UiMessage message;
    string failure;

    // Refresh state

    int frame;
    string lastSig = "";
    bool scaleWarned;
    PlayerInventory inv;
    Func<int, int> counter = _ => 0;
    HashSet<int> stationTiles = new();
    int combinedType;
    int[] blocked = Array.Empty<int>();

    // Widgets

    PngButton recModeBtn;
    UITextPanel<string> tabStorage, tabCrafting, tabStations, lootAllBtn, depositAllBtn, stackBtn;
    UITextPanel<string> closeBtn, clearBtn, craftableBtn, shimmerBtn, craft1, craftMax, takeBtn, refreshBtn, batchLabel;
    IconChoice dirBtn;
    List<(string key, IconChoice btn)> sortBtns;
    readonly Dictionary<UITextPanel<string>, Func<bool>> lit = new();
    List<(int delta, UITextPanel<string> btn)> batchBtns;
    SearchBox searchBox;
    StatusLine status;
    RecipeSlot recipeSlot;
    List<CategoryChip> chips;
    IconGrid storageGrid, invGrid, recipeGrid, stationGrid, stationsGrid;

    // Vanilla layout only: coin and ammo columns, their captions, and the icon tabs and action buttons.
    IconGrid coinGrid, ammoGrid;
    VCaption coinCap, ammoCap;
    VButton[] vTabs;
    VButton vDeposit, vLoot, vQuick, vInvBtn, vDepositAll, vLootAll, vCraft;
    RecipeDetail detailPanel;
    StationsHeader stationsHeader;
    UIPanel keyboard;

    // Layout bookkeeping

    readonly HashSet<UIElement> attached = new();
    readonly Dictionary<UIElement, (float w, float wp, float h, float hp)> baseOf = new();
    readonly Dictionary<UIElement, float> textPs = new();
    readonly List<UITextPanel<string>> textButtons = new();

    public string Query
    {
        get => queries[Tab];
        set => queries[Tab] = value;
    }

    string IUiHost.Message => message?.Text;

    public void Flash(string text, string tone = "text") => message = new UiMessage(text, tone, Environment.TickCount64 + 4000);

    public static Color ToneColor(string tone) => tone switch
    {
        "dim" => Pal.Dim, "good" => Pal.Good, "bad" => Pal.Bad, "warn" => Pal.Warn, "accent" => Pal.Accent, _ => Pal.Text,
    };

    /// <summary>Creates a text button that plays the menu sound and runs <paramref name="onClick"/>. Its text size is tracked so part scaling can resize it.</summary>
    UITextPanel<string> Button(string label, float width, Action onClick, float scale = .78f, Action onHold = null)
    {
        var b = onHold != null ? new HoldTextPanel(label, scale) { OnHold = onHold } : new UITextPanel<string>(label, scale, false);
        b.SetPadding(5);
        b.Width.Set(width, 0f);
        b.BackgroundColor = Pal.Button;
        b.OnLeftClick += (evt, el) => { SoundEngine.PlaySound(SoundID.MenuTick); onClick(); };
        textPs[b] = 1f;
        textButtons.Add(b);
        return b;
    }

    /// <summary>Highlights a text button while <paramref name="on"/> returns true.</summary>
    void Lit(UITextPanel<string> b, Func<bool> on) => lit[b] = on;

    void SetBtn(UITextPanel<string> b, string text, float scale = .78f)
        => b.SetText(text, scale * (textPs.TryGetValue(b, out float k) ? k : 1f), false);

    /// <summary>Creates an icon button. <paramref name="tex"/> picks the icon (it may change at runtime), <paramref name="lit"/> underlines the button while it returns true, and <paramref name="onHold"/> runs on a long press.</summary>
    PngButton Png(Func<string> tex, float w, float h, float box, Action onClick, Func<string> tip = null, Func<bool> lit = null, Action onHold = null)
        => new PngButton(this, tex, w, h, box, tip, onClick, onHold, lit);

    /// <summary>Sets a position relative to the panel, optionally aligned to its right or bottom edge.</summary>
    static void Place(UIElement el, float left, float top, float? hAlign = null, float? vAlign = null)
    {
        el.Left.Set(left, 0f);
        el.Top.Set(top, 0f);
        if (hAlign.HasValue) el.HAlign = hAlign.Value;
        if (vAlign.HasValue) el.VAlign = vAlign.Value;
    }

    /// <summary>Fills a region: <paramref name="bottomTrim"/> pixels are left free at the bottom, and the width can mix pixels and a percentage of the panel.</summary>
    static void Box(UIElement el, float leftPx, float leftPct, float top, float widthPx, float widthPct, float bottomTrim)
    {
        el.Left.Set(leftPx, leftPct);
        el.Top.Set(top, 0f);
        el.Width.Set(widthPx, widthPct);
        el.Height.Set(-(top + bottomTrim), 1f);
    }

    /// <summary>Adds or removes an element from the panel, tracking what is attached so it is never added twice.</summary>
    void Has(UIElement el, bool on)
    {
        if (on) { if (attached.Add(el)) Panel.Append(el); }
        else if (attached.Remove(el)) Panel.RemoveChild(el);
    }

    /// <summary>Builds the panel and every widget once. Positions are decided later by <see cref="LayoutTab"/>.</summary>
    public override void OnInitialize()
    {
        Panel = new UIPanel();
        Panel.Width.Set(840, 0f);
        Panel.MaxWidth.Set(0, .98f);
        Panel.Height.Set(520, 0f);
        Panel.MaxHeight.Set(0, .96f);
        Panel.HAlign = .5f;
        Panel.Top.Set(PanelTop, 0f);
        Panel.SetPadding(10);
        Panel.BackgroundColor = Pal.Panel;
        Append(Panel);

        tabStorage = Button("Storage", 88, () => SetTab("storage"));
        tabCrafting = Button("Crafting", 92, () => SetTab("crafting"));
        tabStations = Button("Stations", 92, () => SetTab("stations"));
        Lit(tabStorage, () => Tab == "storage");
        Lit(tabCrafting, () => Tab == "crafting");
        Lit(tabStations, () => Tab == "stations");
        closeBtn = Button("X", 40, () => Host.Close());

        sortBtns = new (string, string, string, string)[]
        {
            ("Type", "SortID", null, "Sort by type"), ("Name", "SortName", null, "Sort by name"),
            ("Stack", "SortNumber", null, "Sort by stack size"), ("Rarity", "SortValue", null, "Sort by rarity"),
            ("Mod", null, "@", "Sort by mod"),
        }.Select(t =>
        {
            string key = t.Item1;
            return (key, new IconChoice(t.Item2 == null ? null : "Common/UI/Icons/" + t.Item2, t.Item3, () => sort == key, () => SetSort(key), () => t.Item4));
        }).ToList();
        dirBtn = new IconChoice(null, "up", () => !ascending, () => { ascending = !ascending; Rebuild(); }, () => ascending ? "Ascending" : "Descending");
        searchBox = new SearchBox(this);
        searchBox.Height.Set(32, 0f);
        clearBtn = Button("Clear", 62, () => { Query = ""; Rebuild(true); });
        recModeBtn = Png(() => "Search", 28, 28, 28,
            () => { RecMode = RecMode == "name" ? "ingredient" : "name"; Rebuild(true); },
            () => "Search by " + (RecMode == "name" ? "name" : "ingredient"));
        craftableBtn = Button("Craftable only: Off", 156, () => { onlyCraftable = !onlyCraftable; Rebuild(true); });
        Lit(craftableBtn, () => onlyCraftable);
        shimmerBtn = Button("Shimmer: Off", 118, () => { shimmerMode = (shimmerMode + 1) % 3; Rebuild(true); });
        Lit(shimmerBtn, () => shimmerMode != 0);
        recipeSlot = new RecipeSlot(this);
        chips = Catalog.Categories.Select(n => new CategoryChip(this, n)).ToList();

        storageGrid = new IconGrid(48) { OnTap = (item, _) => OnStorageTap(item) };
        WireHold(storageGrid, "storage");
        invGrid = new IconGrid(44) { Backdrop = true, OnTap = (item, _) => OnInventoryTap(item) };
        WireHold(invGrid, "inventory");
        recipeGrid = new IconGrid(48) { OnTap = (item, _) => SelectRecipe((RecipeDesc)item.Tag) };
        WireHold(recipeGrid, "recipe");
        detailPanel = new RecipeDetail(this);
        stationGrid = new IconGrid(28) { ScrollW = 0, OnTap = (item, _) => RemoveStation("s" + item.Index) };
        stationsGrid = new IconGrid(48) { Backdrop = true, OnTap = (item, _) => OnStationTap(item) };
        WireHold(stationsGrid, "station");

        // The vanilla inventory keeps every slot where it is: the hotbar slot in use is drawn yellow, coins and ammo sit in their own columns.
        // The recipe tip lists the ingredients next to the finger; the game's tooltip would cover it.
        recipeGrid.HideTooltip = () => UiScale.Vanilla && Tab == "crafting" && Selected != null && Detail != null && HeldItem.Current == null;
        invGrid.RealItem = coinGridRealItem;
        invGrid.IsSelected = item => selInvSlot >= 0 && item.Slot == selInvSlot;
        storageGrid.IsSelected = item => selStoreType > 0 && item.Type == selStoreType && item.Prefix == selStorePrefix;
        invGrid.IsActive = item => item.Slot >= 0 && item.Slot < 10 && item.Slot == Main.LocalPlayer.selectedItem;
        invGrid.OnTap = (item, _) => OnInvTap(item);
        coinGrid = new IconGrid(40) { ScrollW = 0, OnTap = (item, _) => OnInvTap(item) };
        WireHold(coinGrid, "inventory");
        ammoGrid = new IconGrid(40) { ScrollW = 0, OnTap = (item, _) => OnInvTap(item) };
        WireHold(ammoGrid, "inventory");
        coinGrid.RealItem = coinGridRealItem;
        ammoGrid.RealItem = coinGridRealItem;
        coinGrid.IsSelected = invGrid.IsSelected;
        ammoGrid.IsSelected = invGrid.IsSelected;
        coinCap = new VCaption("Coins", 40);
        ammoCap = new VCaption("Ammo", 40);

        vTabs = new[]
        {
            new VButton(() => "DepositAll", null, VTabSize, 28, 28, () => SetTab("storage"), () => "Storage", null, () => Tab == "storage"),
            new VButton(() => "Crafting", null, VTabSize, 28, 28, () => SetTab("crafting"), () => "Crafting", null, () => Tab == "crafting"),
            new VButton(() => "Stations", null, VTabSize, 24, 22, () => SetTab("stations"), () => "Stations", null, () => Tab == "stations"),
        };
        // The game's inventory icon, top left like the vanilla screen: it closes the storage screen, as the inventory button does for the inventory.
        vInvBtn = new VButton(() => "Storage", null, VTabSize, 28, 26, () => Host.Close(), () => "Close", null, () => true);
        vDeposit = new VButton(() => "DepositAll", "Deposit", VBigBtn, 28, 28, OnVDeposit, () => "Deposit the selected item", null, null, () => true);
        vLoot = new VButton(() => "LootAll", "Loot", VBigBtn, 28, 28, OnVLoot, () => "Take the selected item", null, null, () => true);
        vDepositAll = new VButton(() => "DepositAll", null, VSmallBtn, 26, 26, OnDepositAll, () => "Deposit all", null, null, () => true);
        vLootAll = new VButton(() => "LootAll", null, VSmallBtn, 26, 26, OnLootAll, () => "Loot all", null, null, () => true);
        // The Craft button shows the selected recipe's item, like the game's craft button.
        vCraft = new VButton(() => "Crafting", "Craft", VBigBtn, 28, 28, () => DoCraft(Batch, false), () => "Craft", null, null, null, () => Selected != null ? Selected.ResultType : 0);
        vQuick = new VButton(() => StackMode.IsSimilar ? "SimilarStack" : "QuickStack", null, VSmallBtn, 24, 24, OnQuickStack,
            () => StackMode.IsSimilar ? "Similar stack (hold to switch)" : "Quick stack (hold to switch)", OnToggleSimilar, null, () => true);
        stationsHeader = new StationsHeader(this);

        craft1 = Button("Craft x1", 124, () => DoCraft(Batch, false));
        craftMax = Button("Craft max", 96, () => DoCraft(0, true));
        batchBtns = new (string, float, int)[]
            { ("-100", 52, -100), ("-10", 46, -10), ("-1", 40, -1), ("x1", 72, 0), ("+1", 40, 1), ("+10", 46, 10), ("+100", 52, 100) }
            .Select(t => (t.Item3, Button(t.Item1, t.Item2, () => AdjustBatch(t.Item3)))).ToList();
        batchLabel = batchBtns[3].btn;

        status = new StatusLine(this);
        lootAllBtn = Button("Take All", 92, OnLootAll);
        depositAllBtn = Button("Deposit All", 128, OnDepositAll);
        stackBtn = Button("Quick Stack", 128, OnQuickStack, .78f, OnToggleSimilar);
        takeBtn = Button("Take: 1", 92, () => { takeMode = (takeMode + 1) % TakeModes.Length; UpdateLabels(); });
        refreshBtn = Button("Refresh", 82, () => { Host.Rescan(); Refresh(true); });

        editBtn = Button("Edit", 56, ToggleEdit);
        resetBtn = Button("Reset", 62, ResetTabLayout);
        overlay = new EditOverlay(this);
        BuildKeyboard();
        Snapshot();
        LayoutStore.Relayout = () => { if (Panel != null) LayoutTab(); };
        LayoutTab();
    }

    /// <summary>Builds the on-screen keyboard used when the native one is unavailable.</summary>
    void BuildKeyboard()
    {
        keyboard = new UIPanel();
        keyboard.SetPadding(6);
        keyboard.BackgroundColor = Pal.Keyboard;
        keyboard.Width.Set(512, 0f);
        keyboard.Height.Set(182, 0f);
        keyboard.HAlign = .5f;
        keyboard.VAlign = 1f;
        keyboard.Top.Set(-2, 0f);

        for (int r = 0; r < KeyRows.Length; r++)
            for (int k = 0; k < KeyRows[r].Length; k++)
            {
                string ch = KeyRows[r][k];
                var key = Button(ch == "<" ? "Del" : ch, 46, () => TypeKey(ch), .85f);
                Place(key, k * 50, r * 34);
                keyboard.Append(key);
            }

        var space = Button("Space", 200, () => TypeKey(" "), .85f);
        Place(space, 0, 136);
        keyboard.Append(space);
        var clear = Button("Clear", 100, () => { Query = ""; Rebuild(true); }, .85f);
        Place(clear, 204, 136);
        keyboard.Append(clear);
        var done = Button("Done", 190, () => SetKeyboard(false), .85f);
        Place(done, 308, 136);
        keyboard.Append(done);
    }

    /// <summary>Per-frame work: hold hints, keyboard input and a refresh about twice a second.</summary>
    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (Panel == null) return;

        UpdateHoldHints();
        if (OverUi(Main.MouseScreen.X, Main.MouseScreen.Y)) Main.LocalPlayer.mouseInterface = true;

        foreach (var b in textButtons)
            b.BackgroundColor = lit.TryGetValue(b, out var on) && on() ? Pal.TabOn : b.IsMouseHovering ? Pal.ButtonHover : Pal.Button;

        if (NativeOpen)
        {
            var r = NativeKeyboard.Poll();
            if (r.HasValue)
            {
                var (text, closed) = r.Value;
                if (text != null && text != Query)
                {
                    Query = text.Length > 40 ? text.Substring(0, 40) : text;
                    Rebuild(true);
                }
                if (closed)
                {
                    NativeOpen = false;
                    // The phone keyboard never came up: fall back to the on-screen one.
                    if (!NativeKeyboard.WasShown) SetKeyboard(true);
                }
            }
            else NativeOpen = false;
        }

        if (++frame % 30 == 0)
        {
            if (UiScale.Scale < .999f && !UiScale.ScaleSupported && !scaleWarned)
            {
                scaleWarned = true;
                Flash("UI scaling failed, showing at 100%: " + UiScale.ScaleProblem, "bad");
            }
            Refresh(false);
        }
    }
}
