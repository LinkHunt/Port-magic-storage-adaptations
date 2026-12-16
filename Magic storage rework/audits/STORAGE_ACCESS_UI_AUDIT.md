# Storage Access UI Audit

Date: 2026-12-16
Branch: `feature/msr-storage-foundation`

## Reference comparison

### Original Magic Storage

- Original `StorageUIState` separates the storage grid, inventory, deposit-all, filtering/sorting controls, and item interaction.
- `StorageGUI.UIMethods` uses the mouse cursor for single-item right-click withdrawal and has repeat-withdraw timing. The full original UI relies on shared UI infrastructure and is not copied into MSR.
- Original `UIStorageControlDepositPlayerInventoryButton` iterates the chosen inventory and leaves unaccepted items in their original slots; favorited items are skipped.

### Admin BunnyLoader reference

- Admin `StorageUIState` is a useful BunnyLoader UIState/UserInterface and touch-first layout reference.
- Admin `StorageUIState.Actions` demonstrates taking one/ten/full stacks into the player's inventory and deposit-all behavior.
- Admin UI depends on its own reduced item metadata, catalog, and custom UI widgets. MSR does not copy those types or its reduced item storage model.

### BunnyLoader API and ExampleMod reference

- Uses the official ExampleMod pattern: client-only `ModSystem`, `UserInterface`, `UIState`, `UpdateUI`, and a `LegacyGameInterfaceLayer` inserted before vanilla mouse text.
- Uses standard `UIPanel`, `UIText`, `UIElement.OnLeftClick/OnRightClick`, and `Main.LocalPlayer.mouseInterface` to prevent clicks passing through the panel.
- This source-level pattern is taken from the selected `ExampleModCSharp/Common/UI/ExampleCoinsUI` reference and current BunnyLoader ExampleMod source.

## Current first-pass behavior

- Right-clicking a connected Storage Access tile resolves the network and opens the UI for its Heart.
- The screen lists stored item identities aggregated across active units, preserving distinct prefix/custom ItemIO identities.
- Left-click a row to withdraw up to one max stack into the first 50 player inventory slots.
- Right-click a row to withdraw one item into the inventory.
- Deposit All moves non-favorited items from the first 50 inventory slots into the network; unaccepted remainder stays in place.
- The UI refreshes after successful changes and reports invalid network/full inventory conditions.
- Rows are paged to fit a phone screen; the UI marks the pointer as handled while hovering the panel.

## Explicitly incomplete

- No item icon drawing or original UI asset skin is wired yet; rows are text-only.
- Search, filtering, sort controls, item categories, cursor-based withdrawal, mouse-held repeat withdrawal, bank/coin/ammo deposit, and inventory tab rendering are not implemented.
- Crafting UI remains separate and unimplemented.
- No build, in-game, touch, save/load, or item-hook test has been run.

## Required tests

- [ ] Open/close Storage Access on mobile.
- [ ] Access tile disconnected, invalid network, missing Heart, and multiple Hearts.
- [ ] List aggregates same full ItemIO identity but keeps different prefixes/custom data separate.
- [ ] Left-click full stack into existing compatible inventory stacks.
- [ ] Left-click when inventory needs multiple empty slots.
- [ ] Right-click withdraw exactly one.
- [ ] Full inventory leaves storage unchanged.
- [ ] Deposit All skips favorites and preserves overflow in original inventory slots.
- [ ] Repeated open/close does not duplicate UI elements or stale rows.
- [ ] Touches inside UI do not trigger world tile/item actions.
- [ ] Performance with large storage networks and many distinct item identities.


## Exact BunnyLoader UI source references

Checked against BunnyLoader commit `fa05333f0496e670cf02bc36c73318019d061112`:

- `samples/ExampleMod/Common/UI/ExampleCoinsUI/ExampleCoinsUI.cs` — UIState layout, UIPanel/UIText composition, click callbacks, and mouse-interface handling.
- `samples/ExampleMod/Common/UI/ExampleCoinsUI/ExampleCoinsUISystem.cs` — client-only ModSystem, UserInterface lifecycle, UpdateUI, and interface-layer insertion.
- `csharp/BunnyLoader/Terraria/UI/UIElement.cs` — OnLeftClick/OnRightClick, Append/Remove, ContainsPoint, and IgnoresMouseInteraction.
- `csharp/BunnyLoader/Terraria/UI/UserInterface.cs` — state update/draw and touch input-region registration.
- `csharp/BunnyLoader/Terraria/GameContent/UI/Elements/UIText.cs` — UIText constructors and SetText overloads.

Links:
- https://github.com/JonataOliveiraa/Bunny-Loader/blob/fa05333f0496e670cf02bc36c73318019d061112/samples/ExampleMod/Common/UI/ExampleCoinsUI/ExampleCoinsUI.cs
- https://github.com/JonataOliveiraa/Bunny-Loader/blob/fa05333f0496e670cf02bc36c73318019d061112/samples/ExampleMod/Common/UI/ExampleCoinsUI/ExampleCoinsUISystem.cs
- https://github.com/JonataOliveiraa/Bunny-Loader/blob/fa05333f0496e670cf02bc36c73318019d061112/csharp/BunnyLoader/Terraria/UI/UIElement.cs
- https://github.com/JonataOliveiraa/Bunny-Loader/blob/fa05333f0496e670cf02bc36c73318019d061112/csharp/BunnyLoader/Terraria/UI/UserInterface.cs
- https://github.com/JonataOliveiraa/Bunny-Loader/blob/fa05333f0496e670cf02bc36c73318019d061112/csharp/BunnyLoader/Terraria/GameContent/UI/Elements/UIText.cs
