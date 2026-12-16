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

/// <summary>Actions: taking, storing, crafting and installing stations.</summary>
public partial class StorageUIState
{
    /// <summary>Shows a message, then refreshes so the lists match the change.</summary>
    void AfterChange(string text, string tone)
    {
        if (!string.IsNullOrEmpty(text)) Flash(text, tone);
        Refresh(true);
    }

    /// <summary>Takes 1, 10 or a full stack of the tapped item, depending on the Take mode.</summary>
    void OnStorageTap(GridItem item)
    {
        var s = Session;
        if (s == null || !s.Valid) return;
        if (UiScale.Vanilla)
        {
            // Vanilla layout: a tap only selects. The Loot button takes the selected item.
            bool same = selStoreType == item.Type && selStorePrefix == item.Prefix;
            selInvSlot = -1;
            selStoreType = same ? 0 : item.Type;
            selStorePrefix = same ? 0 : item.Prefix;
            return;
        }
        string mode = TakeModes[takeMode];
        int max = ItemIds.MaxStackOf(item.Type);
        int want = mode == "1" ? 1 : mode == "10" ? 10 : max;
        if (Online) { MpTake(item.Type, item.Prefix, want); return; }
        int got = Transfer.Withdraw(s.Group, inv, item.Type, item.Prefix, want);
        if (got > 0) SoundEngine.PlaySound(SoundID.Grab);
        AfterChange(got > 0 ? $"Took {got} {ItemMetaCache.NameOf(item.Type)}" : "Your inventory is full", got > 0 ? "good" : "warn");
    }

    /// <summary>Tapping an inventory slot: on the Crafting tab it shows the recipes that make or use the item, elsewhere it stores the item.</summary>
    void OnInvTap(GridItem item)
    {
        if (Tab == "crafting") { SetSlotItem(item.Type); return; }
        if (UiScale.Vanilla && Tab == "storage")
        {
            // Vanilla layout: a tap only selects. The Deposit button stores the selected item.
            bool same = selInvSlot == item.Slot;
            selStoreType = 0;
            selInvSlot = same ? -1 : item.Slot;
            return;
        }
        OnInventoryTap(item);
    }

    /// <summary>Installs the tapped item as a station if it is one, otherwise stores it.</summary>
    void OnInventoryTap(GridItem item)
    {
        var s = Session;
        if (s == null || !s.Valid) return;
        if (item.Favorited) { Flash("Favorited items stay in your inventory.", "warn"); return; }
        var entry = inv.Entries().FirstOrDefault(e => e.Slot == item.Slot);
        if (entry == null || TryInstallFromSlot(item.Slot, item.Type)) return;
        if (Online)
        {
            MpDeposit((g, i) => Transfer.DepositSlotPublic(g, i, entry), "No room for that in the network", "Stored");
            return;
        }
        int moved = Transfer.DepositSlotPublic(s.Group, inv, entry);
        if (moved > 0) SoundEngine.PlaySound(SoundID.Grab);
        AfterChange(moved > 0 ? $"Stored {moved} {ItemMetaCache.NameOf(item.Type)}" : "No room for that in the network", moved > 0 ? "good" : "warn");
    }

    /// <summary>The Deposit button: stores the selected inventory item.</summary>
    void OnVDeposit()
    {
        var s = Session;
        if (s == null || !s.Valid) return;
        if (selInvSlot < 0) { Flash("Select an item first, or use Deposit all.", "warn"); return; }

        int slot = selInvSlot;
        var entry = inv.Entries().FirstOrDefault(e => e.Slot == slot);
        selInvSlot = -1;
        if (entry == null) { Flash("That item is no longer there", "warn"); return; }
        if (entry.Favorited) { selInvSlot = slot; Flash("Favorited items stay in your inventory.", "warn"); return; }
        if (Online)
        {
            MpDeposit((g, i) => Transfer.DepositSlotPublic(g, i, entry), "No room for that in the network", "Stored");
            return;
        }
        int moved = Transfer.DepositSlotPublic(s.Group, inv, entry);
        if (moved > 0) SoundEngine.PlaySound(SoundID.Grab);
        AfterChange(moved > 0 ? $"Stored {moved} {ItemMetaCache.NameOf(entry.Type)}" : "No room for that in the network", moved > 0 ? "good" : "warn");
    }

    /// <summary>The Loot button: takes the selected stored item into the inventory (amount from the Take button).</summary>
    void OnVLoot()
    {
        var s = Session;
        if (s == null || !s.Valid) return;
        if (selStoreType <= 0) { Flash("Select an item first, or use Loot all.", "warn"); return; }

        int type = selStoreType, prefix = selStorePrefix;
        string mode = TakeModes[takeMode];
        int want = mode == "1" ? 1 : mode == "10" ? 10 : ItemIds.MaxStackOf(type);
        if (Online) { MpTake(type, prefix, want); return; }
        int got = Transfer.Withdraw(s.Group, inv, type, prefix, want);
        if (got > 0) SoundEngine.PlaySound(SoundID.Grab);
        if (s.Group.Count(type) <= 0) selStoreType = 0;
        AfterChange(got > 0 ? $"Took {got} {ItemMetaCache.NameOf(type)}" : "Your inventory is full", got > 0 ? "good" : "warn");
    }

    void OnLootAll()
    {
        var s = Session;
        if (s == null || !s.Valid) return;
        if (Online) { MpLootAll(); return; }
        int n = Transfer.WithdrawAll(s.Group, inv);
        if (n > 0) SoundEngine.PlaySound(SoundID.Grab);
        AfterChange(n > 0 ? $"Took {n} items" : s.Group.Used > 0 ? "Your inventory is full" : "The network is empty", n > 0 ? "good" : "warn");
    }

    void OnDepositAll()
    {
        var s = Session;
        if (s == null || !s.Valid) return;
        if (Online) { MpDeposit((g, i) => Transfer.DepositAll(g, i), "Nothing to store", "Stored"); return; }
        int n = Transfer.DepositAll(s.Group, inv);
        if (n > 0) SoundEngine.PlaySound(SoundID.Grab);
        AfterChange(n > 0 ? $"Stored {n} items" : "Nothing to store", n > 0 ? "good" : "warn");
    }

    /// <summary>Stores items that match what is already stored. Similar mode also stores items of the same category.</summary>
    void OnQuickStack()
    {
        var s = Session;
        if (s == null || !s.Valid) return;
        bool sim = StackMode.IsSimilar;
        if (Online)
        {
            MpDeposit((g, i) => sim ? Transfer.SimilarStack(g, i, t => ItemMetaCache.Of(t).Category) : Transfer.QuickStack(g, i),
                sim ? "Nothing similar to what is stored" : "Nothing matched what is stored", sim ? "Similar stacked" : "Quick stacked");
            return;
        }
        int n = sim ? Transfer.SimilarStack(s.Group, inv, t => ItemMetaCache.Of(t).Category) : Transfer.QuickStack(s.Group, inv);
        if (n > 0) SoundEngine.PlaySound(SoundID.Grab);
        AfterChange(n > 0 ? $"{(sim ? "Similar stacked" : "Quick stacked")} {n} items"
            : sim ? "Nothing similar to what is stored" : "Nothing matched what is stored", n > 0 ? "good" : "warn");
    }

    void OnToggleSimilar()
    {
        bool on = StackMode.ToggleSimilar();
        UpdateLabels();
        Flash(on ? "Similar stack: also stores items like what is stored" : "Quick stack: exact matches only", "accent");
    }

    void SelectRecipe(RecipeDesc desc)
    {
        Selected = desc;
        Batch = Math.Max(1, Math.Min(Batch, BatchCap()));
        Refresh(true);
    }

    /// <summary>Crafts the selected recipe the given number of times (or as many as possible), taking ingredients from storage first, then the inventory.</summary>
    void DoCraft(int times, bool max)
    {
        var s = Session;
        var desc = Selected;
        if (s == null || !s.Valid || desc == null) { Flash("Tap a recipe first.", "warn"); return; }
        if (desc.Shimmer) { Flash("Shimmer results can't be crafted. Shimmer the item in liquid.", "warn"); return; }

        Refresh(true);
        var ctx = Ctx();
        int cap = Math.Max(1, 999 / Math.Max(1, desc.ResultStack));
        int n = max ? RecipeLogic.MaxCrafts(desc, ctx, cap) : Math.Min(times, cap);

        if (n <= 0)
        {
            var why = RecipeLogic.Evaluate(desc, ctx);
            Flash(why.MissingStations.Count > 0 ? "A crafting station is missing."
                : why.MissingConditions.Count > 0 ? "A requirement is not met." : "Not enough ingredients.", "bad");
            return;
        }
        if (!max && !RecipeLogic.PlanIngredients(desc, ctx.Count, n).Ok)
        {
            Flash($"Not enough for x{n}. You can craft x{RecipeLogic.MaxCrafts(desc, ctx, cap)}.", "bad");
            return;
        }

        if (Online) { MpCraft(desc, ctx, n); return; }

        Player player = Main.LocalPlayer;
        var result = RecipeLogic.Craft(desc, ctx, n, Transfer.MakePools(s.Group, inv),
            Transfer.MakeDeliver(inv, ItemIds.MaxStackOf, (type, count) => PlayerInventory.DropAtPlayer(player, type, count)));

        if (result.Ok)
        {
            RecipeBook.NotifyCrafted(desc, n);
            SoundEngine.PlaySound(SoundID.Grab);
            AfterChange($"Crafted {ItemMetaCache.NameOf(desc.ResultType)} x{desc.ResultStack * n}", "good");
        }
        else
        {
            string why = result.Reason switch
            {
                "Station" => "missing station", "Condition" => "requirement not met",
                "Ingredients" => "not enough ingredients", "Changed" => "contents changed", _ => result.Reason,
            };
            AfterChange("Could not craft: " + why, "bad");
        }
    }

    bool IsUsefulStation(int type)
    {
        if (type == combinedType || RecipeBook.IsEnvironmentItem(type)) return true;
        var needed = RecipeBook.RequiredStationTiles();
        return RecipeBook.StationTilesOfItem(type, combinedType).Any(needed.Contains);
    }

    bool TryInstallFromSlot(int slot, int type)
    {
        var s = Session;
        if (s == null || !s.Valid) return false;

        if (RecipeBook.GraveyardItemTypes().Contains(type)) return InstallGraves(slot, type);

        if (!IsUsefulStation(type) || s.Heart.Stations.Contains(type)) return false;
        if (s.Heart.Stations.Count + s.Heart.LostStations.Count >= StorageDefs.MaxStations)
        {
            Flash("The Storage Heart has no free station slots.", "warn");
            return true;
        }
        if (Online) return MpInstall(slot, type, 0, 1);
        if (inv.Take(slot, 1) < 1) return false;

        s.Heart.Stations.Add(type);
        SoundEngine.PlaySound(SoundID.Item37);
        AfterChange("Installed " + ItemMetaCache.NameOf(type), "good");
        return true;
    }

    bool InstallGraves(int slot, int type)
    {
        var s = Session;
        int room = StorageDefs.GraveyardRequired - s.Heart.Graves.Count;
        if (room <= 0)
        {
            Flash($"The Graveyard is already complete ({StorageDefs.GraveyardRequired}/{StorageDefs.GraveyardRequired}).", "warn");
            return true;
        }

        var entry = inv.Entries().FirstOrDefault(e => e.Slot == slot);
        if (Online) return MpInstall(slot, type, 1, Math.Min(room, entry != null ? entry.Stack : 1));
        int got = inv.Take(slot, Math.Min(room, entry != null ? entry.Stack : 1));
        if (got < 1) return false;

        for (int k = 0; k < got; k++) s.Heart.Graves.Add(type);
        SoundEngine.PlaySound(SoundID.Item37);
        int n = s.Heart.Graves.Count;
        AfterChange($"Installed {ItemMetaCache.NameOf(type)} ({n}/{StorageDefs.GraveyardRequired} gravestones)"
            + (n >= StorageDefs.GraveyardRequired ? " - Graveyard recipes unlocked" : ""), "good");
        return true;
    }

    void OnStationTap(GridItem item)
    {
        string key = item.Tag as string ?? "s" + item.Index;
        if (selectedStation == key)
        {
            selectedStation = null;
            RemoveStation(key);
            return;
        }
        selectedStation = key;
        Flash(ItemMetaCache.NameOf(item.Type) + " - tap again to take it back", "accent");
        Refresh(true);
    }

    /// <summary>key: "s&lt;index&gt;" for a station, "g&lt;itemType&gt;" for one installed gravestone.</summary>
    void RemoveStation(string key)
    {
        var s = Session;
        if (s == null || !s.Valid || string.IsNullOrEmpty(key)) return;
        Player player = Main.LocalPlayer;

        if (key[0] == 'g')
        {
            if (!int.TryParse(key.AsSpan(1), out int graveType)) return;
            int at = s.Heart.Graves.IndexOf(graveType);
            if (at < 0) return;
            if (Online) { selectedStation = null; MpRemoveStation(1, graveType); return; }
            s.Heart.Graves.RemoveAt(at);
            selectedStation = null;
            if (inv.Give(graveType, 0, 1) < 1) PlayerInventory.DropAtPlayer(player, graveType, 1);
            AfterChange("Removed " + ItemMetaCache.NameOf(graveType), "text");
            return;
        }

        if (!int.TryParse(key.AsSpan(1), out int index) || index < 0 || index >= s.Heart.Stations.Count) return;
        int type = s.Heart.Stations[index];
        if (Online) { selectedStation = null; MpRemoveStation(0, type); return; }
        s.Heart.Stations.RemoveAt(index);
        selectedStation = null;
        if (inv.Give(type, 0, 1) < 1) PlayerInventory.DropAtPlayer(player, type, 1);
        AfterChange("Removed " + ItemMetaCache.NameOf(type), "text");
    }
}
