# ExampleModCSharp Reference Audit

Date: 2026-12-16  
Branch: `feature/msr-storage-foundation`  
Reference: `Magic storage rework/ExampleModCSharp/`  
Target reviewed: `Magic storage rework/mod-skeleton/`

## Scope and limits

This is a static source audit. It does not establish that every ExampleMod API is available in the installed BunnyLoader runtime, nor that the MSR skeleton compiles or runs. ExampleModCSharp is a pattern/reference source; the BunnyLoader admin-reference and the actual BunnyLoader source/API remain the compatibility authority. No ExampleMod content was copied into the MSR runtime tree.

## Relevant ExampleMod patterns

### 1. Tile entity placement and lifecycle

Reference: `Content/TileEntities/BasicTileEntity.cs`.

- A `ModTileEntity` stores persistent state through `SaveData(TagCompound)` and `LoadData(TagCompound)`.
- A multi-tile `ModTile` binds its entity through `TileObjectData.newTile.HookPostPlaceMyPlayer = ModContent.GetInstance<T>().Generic_HookPostPlaceMyPlayer`.
- The tile removes its entity in `KillMultiTile` through the entity type's `Kill(i, j)`.
- The sample's 2x2 placement uses `TileObjectData.Style2x2` and coordinate heights `[16, 18]`.
- The sample also demonstrates optional `NetSend/NetReceive`, `Update`, mouse-over, and right-click behavior. MSR is single-player-only, so multiplayer synchronization examples are not a requirement.
- The sample's `IsTileValidForEntity` checks tile type. MSR's stricter top-left/frame validation is a deliberate additional guard, but still needs build/runtime verification.

### 2. Placeable item pattern

Reference: `Content/Items/Placeable/ExampleBlock.cs` and the item at the bottom of `BasicTileEntity.cs`.

- A placeable `ModItem` calls `Item.DefaultToPlaceableTile(ModContent.TileType<Tile>())` in `SetDefaults`.
- Recipes are declared in `AddRecipes` using `CreateRecipe`, ingredient/tile requirements, and `Register`.
- This is a useful structural pattern for Heart, Unit, Access, Connector, Crafting, and Upgrade item classes. Exact MSR recipes must still be read from original Magic Storage source, not copied from ExampleMod.

### 3. Texture and asset path pattern

References: `Common/UI/ExampleCoinsUI/ExampleCoinsUI.cs` and `ExampleMod.cs`.

- The sample loads a UI texture using `ModContent.Request<Texture2D>("ExampleMod/Common/UI/ExampleCoinsUI/ButtonPlay")`.
- It demonstrates that asset paths are mod-relative logical paths without the file extension.
- `ExampleMod.AssetPath` is a convenience constant for its own `Assets/` directory, not a universal BunnyLoader requirement.
- This confirms a reference convention only. It does not prove that MSR's staged `Assets/original/` paths will autoload, or that tile textures can use the same request path. Tile and item autoload conventions must be checked against BunnyLoader's loader implementation before assigning overrides.

### 4. UI lifecycle and interaction

References: `Common/UI/ExampleCoinsUI/ExampleCoinsUISystem.cs` and `ExampleCoinsUI.cs`.

- The example creates a `UserInterface` and `UIState` in `ModSystem.PostSetupContent`, activates the state, updates it from `UpdateUI`, and draws it through a `LegacyGameInterfaceLayer` inserted by `ModifyInterfaceLayers`.
- It uses `UIElement` children, `OnLeftClick`, and `ModContent.Request<Texture2D>` for UI controls.
- It explicitly sets `IgnoresMouseInteraction = true` on a display-only child so clicks pass through to a draggable parent. MSR must not apply this to inventory slots or action buttons, where touch/click capture is required.
- The example is desktop-oriented and does not prove mobile touch behavior, screen-fit layout, or BunnyLoader's mobile input-region behavior. MSR's mobile layout and touch blocking still require dedicated verification.

## Cross-check against current MSR foundation

| Area | Current MSR state | Audit result |
|---|---|---|
| Heart and Unit tile entities | `StorageHeartEntity`, `StorageUnitEntity` exist | Lifecycle structure aligns with ExampleMod's pattern; no compile/runtime verification yet. |
| Entity placement | Hook assigned on Heart and Unit tiles | Matches ExampleMod's placement pattern. Connector is 1x1 and currently has no entity, which is intentional for a passive network link. |
| Entity removal | Heart and Unit use `KillMultiTile` | Matches the sample's cleanup pattern. Unit's non-empty break guard is extra MSR-specific protection. |
| Item classes | Not implemented yet | ExampleMod supplies the basic placeable-item shape; original Magic Storage governs recipes and behavior. |
| Texture wiring | Assets staged under `Assets/original/`; no runtime texture overrides yet | Do not assume the staged paths are loader-ready. Verify BunnyLoader texture resolution first. |
| Storage UI | Not implemented yet | ExampleMod supplies a basic UI lifecycle only. Original Magic Storage governs storage UI behavior; admin-reference is useful for architecture, not a blindly reusable implementation. |
| Save/load | Unit uses `ItemIO.Save/Load` | ExampleMod corroborates TagCompound persistence generally; MSR's full item serialization support is separately documented in Phase 0. |

## Compatibility boundary

The ExampleMod source includes conventional tModLoader-style APIs and is useful for understanding object lifecycle, item defaults, UI composition, and texture path syntax. However, the fact that an API appears in this reference does not independently prove its presence or identical behavior in BunnyLoader. Before wiring assets or building the UI, verify the exact symbols and loader behavior against the BunnyLoader source/API snapshot. No new API assumptions are authorized by this audit.

## Recommended implementation order

1. Verify BunnyLoader's content asset path resolution and tile texture autoload/override rules from its source.
2. Wire the existing Heart, Unit, and Connector textures only after that verification; preserve the original tile sheet/frame layout.
3. Add placeable item classes and original recipes for the five requested components plus the required Storage Unit foundation.
4. Implement Storage Access UI as a separate client-side system, using original Magic Storage behavior as the specification and ExampleMod only for verified lifecycle patterns.
5. Add the Crafting Unit and Storage Upgrade behavior after their original source dependencies and BunnyLoader hooks are audited.
6. Build and run on device; do not mark any stage complete based on static inspection alone.

## Verification status

- Static repository inspection: complete for the references listed above.
- BunnyLoader source/API cross-check for every ExampleMod symbol: incomplete.
- MSR compile: not run.
- In-game placement, texture loading, UI touch, save/load, and item-loss/duplication tests: not run.
