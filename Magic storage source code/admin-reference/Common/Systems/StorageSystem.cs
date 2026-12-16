using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.UI;
using UnifiedStorage.Common.Configs;
using UnifiedStorage.Common.Game;
using UnifiedStorage.Common.Net;
using UnifiedStorage.Common.UI;

namespace UnifiedStorage.Common.Systems;

/// <summary>Opens, updates and draws the storage screen.</summary>
public class StorageSystem : ModSystem
{
    const int CloseDistanceTiles = 9;

    static readonly Regex BuffName = new("buff", RegexOptions.IgnoreCase);
    // BUGGY options (config): layers of the game's interface switched off while the screen is open. The game builds new layer objects every frame,
    // so nothing has to be put back, but the ones switched off are switched on again when the screen closes just in case.
    readonly List<GameInterfaceLayer> hiddenLayers = new();

    static bool Opt(Func<StorageConfig, bool> read)
    {
        try { return read(ModContent.GetInstance<StorageConfig>()); } catch { return false; }
    }

    static bool IsChosenLayer(string n, bool buffs, bool inventory, bool map) =>
        (buffs && BuffName.IsMatch(n)) || (inventory && n == "Vanilla: Inventory") || (map && n == "Vanilla: Map / Minimap");

    void HideChosenLayers(List<GameInterfaceLayer> layers)
    {
        bool buffs = Opt(c => c.RemoveBuffIcons), inventory = Opt(c => c.RemoveInventory) || Opt(c => c.VanillaLayout), map = Opt(c => c.RemoveMap);
        if (!buffs && !inventory && !map) { if (hiddenLayers.Count > 0) ShowHiddenLayers(); return; }

        // Layers from earlier frames that are no longer in the list are dropped, so the list cannot grow. Layers that are still there stay tracked
        // even though they are already switched off, otherwise they would never be switched back on when the screen closes.
        hiddenLayers.RemoveAll(l => !layers.Contains(l));
        foreach (var layer in layers)
        {
            if (!IsChosenLayer(layer.Name, buffs, inventory, map)) continue;
            if (layer.Active) layer.Active = false;
            if (!hiddenLayers.Contains(layer)) hiddenLayers.Add(layer);
        }
    }

    // After the screen closes, every layer the options can hide is switched on again for a few seconds, tracked or not.
    void ForceLayersOn(List<GameInterfaceLayer> layers)
    {
        bool buffs = Opt(c => c.RemoveBuffIcons), inventory = Opt(c => c.RemoveInventory) || Opt(c => c.VanillaLayout), map = Opt(c => c.RemoveMap);
        if (!buffs && !inventory && !map) return;
        foreach (var layer in layers)
            if (!layer.Active && IsChosenLayer(layer.Name, buffs, inventory, map)) layer.Active = true;
    }

    void ShowHiddenLayers()
    {
        foreach (var layer in hiddenLayers) layer.Active = true;
        hiddenLayers.Clear();
    }

    UserInterface ui;
    StorageUIState state;
    (int X, int Y)? anchor;
    bool remote;
    bool opening;
    int rescanTimer;
    GameTime lastTime;

    public bool IsOpen { get; private set; }

    // The vanilla layout opens the game's own inventory state. The game's HUD pieces (life, mana, hotbar, minimap, buffs) all hide while that state is on,
    // so it has to be switched off again no matter how or why the screen closed. ownsInventory is true from the moment we switch it on until we switch it off,
    // whether or not the inventory was already open before; restoreFrames makes sure nothing else turns it back on right after we close.
    bool ownsInventory;
    int restoreFrames;

    // Hide UI is what takes the hotbar, hearts, mana, minimap and buffs away. It is read when the screen opens, and from then on (open, and for a few
    // seconds after closing) it is only ever switched OFF again, never on, unless it was already on when the screen opened.
    bool hudBaseHidden;
    int hudGuardFrames;
    int layerGuardFrames;
    int forceAllFrames;

    static bool HideUiNow()
    {
        try { return Main.hideUI; } catch { return false; }
    }

    void GuardHud()
    {
        try { if (!hudBaseHidden && Main.hideUI) Main.hideUI = false; }
        catch (Exception e) { Log.WarnOnce("guard hud", e); }
    }

    void RestoreHud()
    {
        try { Main.playerInventory = false; } catch (Exception e) { Log.WarnOnce("restore hud", e); }
    }

    /// <summary>Switches the game's inventory state off for good: now, and again for a few frames in case something reopened it.</summary>
    void ReleaseInventory()
    {
        if (!ownsInventory) return;
        RestoreHud();
        ownsInventory = false;
        restoreFrames = 8;
    }

    void RestoreTick()
    {
        try { ShowHiddenLayers(); } catch (Exception e) { Log.WarnOnce("tick layers", e); }
        if (restoreFrames > 0)
        {
            restoreFrames--;
            if (Main.playerInventory) RestoreHud();
        }
        if (hudGuardFrames > 0)
        {
            hudGuardFrames--;
            GuardHud();
        }
        try { StorageProfile.Retry(); } catch (Exception e) { Log.WarnOnce("tick profile", e); }
    }

    /// <summary>The block the screen was opened on.</summary>
    public (int X, int Y)? Anchor => anchor;

    public override void PostSetupContent()
    {
        if (Main.dedServ) return;
        state = new StorageUIState { Host = this };
        ui = new UserInterface();
        ui.SetState(state);

        StorageHooks.Relayout = () => { try { if (IsOpen) state?.LayoutTab(); } catch (Exception e) { Log.WarnOnce("relayout", e); } };
        StorageHooks.ResetLayout = tab => { LayoutStore.ResetParts(tab); StorageHooks.Relayout?.Invoke(); };
    }

    public override void Unload()
    {
        try { ReleaseInventory(); } catch { }
        try { NativeKeyboard.Reset(); GuardHud(); } catch { }
        StorageProfile.Leave();
        StorageHooks.Relayout = null;
        StorageHooks.ResetLayout = null;
        NetworkAccess.Reset();
        RecipeBook.Reset();
        ItemMetaCache.Clear();
    }

    /// <param name="modded">True forces the mod's own screen, even when the game's native chest screen is enabled.</param>
    public void Open(int x, int y, string tab = "storage", bool remote = false, bool modded = false)
    {
        if (ui == null || state == null) return;

        // Vanilla layout with the native option: the game's own chest screen on a virtual container (on a copy of the host's network
        // in a joined multiplayer world). Tabs it cannot show, and any failure, fall through to the mod's own screen below.
        if (!modded && !IsOpen && NativeChest.TryOpen(x, y, tab, remote)) return;

        // A player who joined a world has no network of their own to read: the host sends a copy of it.
        if (NetRole.RemoteClient)
        {
            if (opening) return;
            opening = true;
            StorageNetClient.Request(Msg.Open, w => { w.Write(x); w.Write(y); w.Write(remote); w.Write(true); },
                (ok, text, r) =>
                {
                    opening = false;
                    Say.Text(text, Say.Warn);
                },
                session =>
                {
                    opening = false;
                    Begin(session, x, y, tab, remote);
                });
            return;
        }

        Begin(NetworkAccess.Resolve(x, y), x, y, tab, remote);
    }

    void Begin(ResolvedNetwork session, int x, int y, string tab, bool remote)
    {
        if (!session.Valid && session.Error != "NoHeart" && session.Error != "MultipleHearts")
        {
            Say.Text("This storage network cannot be used right now.", Say.Warn);
            return;
        }

        anchor = (x, y);
        this.remote = remote;
        hudBaseHidden = HideUiNow();
        hudGuardFrames = 0;
        layerGuardFrames = 0;
        IsOpen = true;
        StorageProfile.Enter();
        ui.SetState(state);
        state.Show(session, tab, remote);
        if (UiScale.Vanilla)
        {
            ownsInventory = true;
            restoreFrames = 0;
            Main.playerInventory = true;
        }

        Main.LocalPlayer.releaseUseItem = true;
        SoundEngine.PlaySound(SoundID.MenuOpen);
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (NetRole.RemoteClient) StorageNetClient.Notify(Msg.Close);
        try { ShowHiddenLayers(); } catch (Exception e) { Log.WarnOnce("close layers", e); }
        ReleaseInventory();
        try { StorageProfile.Leave(); } catch (Exception e) { Log.WarnOnce("close profile", e); }
        try { state.LeaveEdit(); } catch (Exception e) { Log.WarnOnce("leave edit", e); }
        try { state.CloseKeyboards(); } catch { }
        try { NativeKeyboard.ForceClose(); } catch { }
        try { state.CancelHold(); } catch { }
        GuardHud();
        hudGuardFrames = 300;
        layerGuardFrames = 300;
        ui.SetState(null);
        SoundEngine.PlaySound(SoundID.MenuClose);
    }

    /// <summary>
    /// The HUD button and /hud: closes the screen if it is open and undoes everything that can keep the HUD away, whatever caused it:
    /// Hide UI, the inventory state, hidden interface layers, a stuck keyboard and its flags, and the touch profile switch.
    /// Every interface layer of the game is forced on for the next two seconds.
    /// </summary>
    public void RestoreAll()
    {
        try { NativeChest.Close(true); } catch (Exception e) { Log.WarnOnce("restore all native chest", e); }
        try { if (IsOpen) Close(); } catch (Exception e) { Log.WarnOnce("restore all close", e); }
        try { ShowHiddenLayers(); } catch (Exception e) { Log.WarnOnce("restore all layers", e); }
        try { NativeKeyboard.Reset(); } catch (Exception e) { Log.WarnOnce("restore all keyboard", e); }
        try { StorageProfile.Leave(); } catch (Exception e) { Log.WarnOnce("restore all profile", e); }

        ownsInventory = false;
        restoreFrames = 0;
        hudBaseHidden = false;
        hudGuardFrames = 300;
        layerGuardFrames = 300;
        forceAllFrames = 120;

        try
        {
            Main.hideUI = false;
            Main.playerInventory = false;
            Main.mapFullscreen = false;
            Main.blockInput = false;
            PlayerInput.WritingText = false;
            Main.drawingPlayerChat = false;
            Main.editSign = false;
            Main.editChest = false;
        }
        catch (Exception e) { Log.WarnOnce("restore all flags", e); }
    }

    public void Rescan()
    {
        if (!IsOpen || anchor == null) return;
        if (NetRole.RemoteClient)
        {
            // The host pushes a new copy whenever the network changes; this asks for one right now.
            StorageNetClient.Notify(Msg.Refresh);
            return;
        }
        state.SetSession(NetworkAccess.Resolve(anchor.Value.X, anchor.Value.Y));
    }

    public override void OnWorldUnload()
    {
        // Each step is guarded so that one failure can never take the game down while it is leaving the world.
        IsOpen = false;
        try { ReleaseInventory(); } catch (Exception e) { Log.WarnOnce("unload inventory", e); }
        try { ShowHiddenLayers(); } catch (Exception e) { Log.WarnOnce("unload layers", e); }
        try { NativeKeyboard.Reset(); GuardHud(); } catch (Exception e) { Log.WarnOnce("unload keyboard", e); }
        opening = false;
        try { StorageProfile.Leave(); } catch (Exception e) { Log.WarnOnce("unload profile", e); }
        anchor = null;
        try { state?.LeaveEdit(); state?.CloseKeyboards(); state?.CancelHold(); } catch (Exception e) { Log.WarnOnce("unload state", e); }
        try { ui?.SetState(null); } catch (Exception e) { Log.WarnOnce("unload ui", e); }
    }

    /// <summary>Keeps taps on the storage screen from reaching the game's own touch controls.</summary>
    void BlockTouchUnder()
    {
        var manager = GUIInputRegionManager.Instance;
        if (manager == null || state?.Panel == null) return;

        float k = UiScale.ActiveScale;
        foreach (var (x, y, w, h) in state.InputRegions())
        {
            Rectangle r = UiScale.ToScreenRect(new CalculatedStyle(x, y, w, h), k);
            if (r.Width > 0 && r.Height > 0) manager.RegisterInputRegion(r);
        }
    }

    public override void UpdateUI(GameTime gameTime)
    {
        lastTime = gameTime;
        try { NativeKeyboard.Tick(); } catch (Exception e) { Log.WarnOnce("keyboard tick", e); }
        if (!IsOpen) { RestoreTick(); return; }
        try
        {
            if (NetRole.RemoteClient && StorageNetClient.TakePushed(out ResolvedNetwork pushed))
            {
                state.SetSession(pushed);
                state.Refresh(true);
            }

            Player player = Main.LocalPlayer;
            if (player.dead || !player.active) { Close(); return; }
            if (ownsInventory) Main.playerInventory = true;
            if (!NativeKeyboard.Active) GuardHud();

            if (!remote && anchor != null)
            {
                double dx = player.Center.X / 16 - anchor.Value.X, dy = player.Center.Y / 16 - anchor.Value.Y;
                if (Math.Sqrt(dx * dx + dy * dy) > CloseDistanceTiles) { Close(); return; }
            }

            try { BlockTouchUnder(); } catch (Exception e) { Log.WarnOnce("touch region", e); }

            UiScale.WithMouse(UiScale.ActiveScale, () =>
            {
                if (state.OverUi(Main.MouseScreen.X, Main.MouseScreen.Y))
                {
                    player.mouseInterface = true;
                    player.noThrow = 2;
                    player.cursorItemIconEnabled = false;
                }
                if (++rescanTimer % 60 == 0 && !NetRole.RemoteClient) Rescan();
                ui.Update(gameTime);
            });
        }
        catch (Exception e) { Log.WarnOnce("storage update failed", e); }
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        try
        {
            if (forceAllFrames > 0)
            {
                forceAllFrames--;
                foreach (var layer in layers)
                    if (!layer.Active && layer.Name != null && layer.Name.StartsWith("Vanilla:")) layer.Active = true;
            }
        }
        catch (Exception e) { Log.WarnOnce("force layers on", e); }

        try
        {
            if (IsOpen) HideChosenLayers(layers);
            else
            {
                if (hiddenLayers.Count > 0) ShowHiddenLayers();
                if (layerGuardFrames > 0) { layerGuardFrames--; ForceLayersOn(layers); }
            }
        }
        catch (Exception e) { Log.WarnOnce("hide chosen layers", e); }

        int i = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
        if (i == -1) return;

        layers.Insert(i, new LegacyGameInterfaceLayer("UnifiedStorage: Storage Screen", () =>
        {
            if (!IsOpen) return true;
            try { BlockTouchUnder(); } catch (Exception e) { Log.WarnOnce("touch region", e); }
            try { UiScale.DrawScaled(UiScale.ActiveScale, () => { ui.Draw(Main.spriteBatch, lastTime); UiDraw.DrawDeferred(Main.spriteBatch); state.DrawRecipeTip(Main.spriteBatch); }); }
            catch (Exception e) { Log.WarnOnce("storage draw failed", e); }
            try { HeldItem.Draw(Main.spriteBatch); }
            catch (Exception e) { Log.WarnOnce("held item draw failed", e); }
            return true;
        }, InterfaceScaleType.UI));
    }
}
