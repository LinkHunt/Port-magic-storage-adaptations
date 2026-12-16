using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.UI.Elements;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.UI;
using magicstoragerework.Components;
using magicstoragerework.Storage;

namespace magicstoragerework.UI;

/// <summary>
/// First functional Storage Access screen. It intentionally keeps the first pass
/// small: text rows, paging, deposit-all, and inventory withdrawal. Search,
/// filtering, sorting, item icons, and the original themed layout are later UI work.
/// </summary>
internal sealed class StorageAccessUIState : UIState
{
    private const int PageSize = 8;
    private const float RowHeight = 36f;

    private sealed class DisplayEntry
    {
        public Item Sample;
        public int Total;
    }

    private UIPanel panel;
    private UIText title;
    private UIText status;
    private UIText pageLabel;
    private readonly List<UIElement> rows = new();
    private List<DisplayEntry> entries = new();
    private int heartX;
    private int heartY;
    private int page;

    public void ShowAt(int x, int y)
    {
        heartX = x;
        heartY = y;
        page = 0;
        RefreshEntries();
    }

    public override void OnInitialize()
    {
        panel = new UIPanel();
        panel.Width.Set(365f, 0f);
        panel.Height.Set(470f, 0f);
        panel.HAlign = 0.5f;
        panel.VAlign = 0.5f;
        panel.SetPadding(10);
        Append(panel);

        title = new UIText("Magic Storage", 0.9f, true);
        title.Left.Set(4f, 0f);
        title.Top.Set(2f, 0f);
        panel.Append(title);

        UIPanel close = MakeButton("X", 30f, 28f, 320f, 0f, () =>
            ModContent.GetInstance<StorageAccessUISystem>().Hide());
        panel.Append(close);

        UIPanel deposit = MakeButton("Deposit all", 112f, 30f, 0f, 40f, DepositAll);
        panel.Append(deposit);

        UIPanel refresh = MakeButton("Refresh", 90f, 30f, 120f, 40f, RefreshEntries);
        panel.Append(refresh);

        status = new UIText(" ", 0.72f, false);
        status.Left.Set(2f, 0f);
        status.Top.Set(78f, 0f);
        panel.Append(status);

        pageLabel = new UIText("Page 1", 0.72f, false);
        pageLabel.Left.Set(125f, 0f);
        pageLabel.Top.Set(424f, 0f);
        panel.Append(pageLabel);

        UIPanel previous = MakeButton("<", 44f, 28f, 70f, 418f, () => ChangePage(-1));
        UIPanel next = MakeButton(">", 44f, 28f, 245f, 418f, () => ChangePage(1));
        panel.Append(previous);
        panel.Append(next);
    }

    private static UIPanel MakeButton(string text, float width, float height, float left, float top, Action action)
    {
        UIPanel button = new();
        button.Width.Set(width, 0f);
        button.Height.Set(height, 0f);
        button.Left.Set(left, 0f);
        button.Top.Set(top, 0f);
        button.OnLeftClick += (evt, element) =>
        {
            SoundEngine.PlaySound(SoundID.MenuTick);
            action();
        };

        UIText label = new(text, 0.72f, false);
        label.HAlign = 0.5f;
        label.VAlign = 0.5f;
        label.IgnoresMouseInteraction = true;
        button.Append(label);
        return button;
    }

    private bool TryGetHeart(out StorageHeartEntity heart)
    {
        StorageNetworkResult network = StorageNetwork.Resolve(heartX, heartY);
        heart = network.Heart;
        return network.Valid && heart != null;
    }

    public void RefreshEntries()
    {
        foreach (UIElement row in rows)
            row.Remove();
        rows.Clear();

        if (!TryGetHeart(out StorageHeartEntity heart))
        {
            entries.Clear();
            status.SetText("Storage network is no longer valid.");
            pageLabel.SetText("Page 0");
            return;
        }

        var rebuilt = new List<DisplayEntry>();
        foreach (Item stored in heart.GetStoredItems())
        {
            if (stored.IsNull || stored.IsAir)
                continue;

            DisplayEntry match = rebuilt.FirstOrDefault(entry =>
                StorageItemStacking.SameIdentity(entry.Sample, stored));

            if (match != null)
            {
                match.Total += stored.stack;
                continue;
            }

            Item sample = stored.Clone();
            if (sample.IsNull || sample.IsAir)
                continue;

            rebuilt.Add(new DisplayEntry { Sample = sample, Total = stored.stack });
        }

        rebuilt.Sort((a, b) =>
        {
            int byName = string.Compare(
                Lang.GetItemNameValue(a.Sample.type),
                Lang.GetItemNameValue(b.Sample.type),
                StringComparison.OrdinalIgnoreCase);
            if (byName != 0) return byName;
            int byType = a.Sample.type.CompareTo(b.Sample.type);
            return byType != 0 ? byType : a.Sample.prefix.CompareTo(b.Sample.prefix);
        });

        entries = rebuilt;
        int maxPage = Math.Max(0, (entries.Count - 1) / PageSize);
        page = Math.Max(0, Math.Min(page, maxPage));
        pageLabel.SetText($"Page {page + 1}/{maxPage + 1}");
        status.SetText($"{entries.Count} item types in connected storage.");

        int first = page * PageSize;
        int last = Math.Min(entries.Count, first + PageSize);
        for (int index = first; index < last; index++)
        {
            DisplayEntry entry = entries[index];
            string label = $"{Lang.GetItemNameValue(entry.Sample.type)}  x{entry.Total}";
            UIPanel row = MakeButton(label, 340f, 32f, 2f, 112f + (index - first) * RowHeight,
                () => Take(entry, Math.Max(1, entry.Sample.maxStack)));
            row.OnRightClick += (evt, element) => Take(entry, 1);
            panel.Append(row);
            rows.Add(row);
        }
    }

    private void ChangePage(int delta)
    {
        int maxPage = Math.Max(0, (entries.Count - 1) / PageSize);
        page = Math.Max(0, Math.Min(page + delta, maxPage));
        RefreshEntries();
    }

    private void Take(DisplayEntry entry, int amount)
    {
        if (!TryGetHeart(out StorageHeartEntity heart))
        {
            status.SetText("Storage network is no longer valid.");
            return;
        }

        if (heart.TryWithdrawToInventory(Main.LocalPlayer, entry.Sample, amount))
        {
            SoundEngine.PlaySound(SoundID.Grab);
            RefreshEntries();
            status.SetText($"Took {Lang.GetItemNameValue(entry.Sample.type)}.");
        }
        else
        {
            status.SetText("Inventory full or item unavailable.");
        }
    }

    private void DepositAll()
    {
        if (!TryGetHeart(out StorageHeartEntity heart))
        {
            status.SetText("Storage network is no longer valid.");
            return;
        }

        Player player = Main.LocalPlayer;
        int moved = 0;
        for (int slot = 0; slot < Math.Min(50, player.inventory.Length); slot++)
        {
            Item item = player.inventory[slot];
            if (item.IsNull || item.IsAir || item.favorited)
                continue;

            moved += heart.Deposit(item);
        }

        if (moved > 0)
            SoundEngine.PlaySound(SoundID.Grab);

        RefreshEntries();
        status.SetText(moved > 0 ? $"Stored {moved} items." : "Nothing could be stored.");
    }

    public override void Update(GameTime gameTime)
    {
        base.Update(gameTime);
        if (panel != null && panel.ContainsPoint(Main.MouseScreen))
            Main.LocalPlayer.mouseInterface = true;
    }
}

[Autoload(Side = ModSide.Client)]
public sealed class StorageAccessUISystem : ModSystem
{
    private UserInterface userInterface;
    private StorageAccessUIState state;

    public override void PostSetupContent()
    {
        userInterface = new UserInterface();
        state = new StorageAccessUIState();
        state.Activate();
    }

    public void Show(int heartX, int heartY)
    {
        if (state == null || userInterface == null)
            return;

        state.ShowAt(heartX, heartY);
        userInterface.SetState(state);
    }

    public void Hide()
        => userInterface?.SetState(null);

    public override void UpdateUI(GameTime gameTime)
    {
        if (userInterface?.CurrentState != null)
            userInterface.Update(gameTime);
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int mouseTextIndex = layers.FindIndex(layer => layer.Name.Equals("Vanilla: Mouse Text"));
        if (mouseTextIndex == -1)
            return;

        layers.Insert(mouseTextIndex, new LegacyGameInterfaceLayer(
            "MagicStorageRework: Storage Access",
            () =>
            {
                if (userInterface?.CurrentState != null)
                    userInterface.Draw(Main.spriteBatch, new GameTime());
                return true;
            },
            InterfaceScaleType.UI));
    }
}
