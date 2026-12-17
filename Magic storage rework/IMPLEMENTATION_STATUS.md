# Implementation Status

Last updated: 2026-12-17

## Batch: Upgrade capacity preserves quarantined slots (2026-12-17)

- Re-audited admin `ItemStore.SetCapacity`: a tier change sets capacity to `Math.Max(newTierCapacity, Slots.Count)`. Admin's slot count includes unresolved item records, not just loadable items.
- Found an MSR parity bug in `StorageUnitEntity.TryUpgradeTo`: the successful upgrade path recalculated expanded capacity from `items.Count` only, ignoring `quarantinedItems`. A unit with unresolved ItemIO records could therefore shrink its effective capacity below its occupied slot count after upgrading.
- Corrected the calculation to use `UsedSlots` (active plus quarantined records), matching the admin's occupied-slot preservation while retaining MSR's raw ItemIO recovery records.
- Also audited the admin catalog references: `Catalog.cs` defines the metadata contract and category set, but the referenced `ItemMetaCache` implementation is absent from the selected repository sources. The admin `StorageBlocked` list only covers portable access/remote/core items that are outside the current MSR scope. No guessed category classifier or out-of-scope item IDs were added.
- Static source checks only. No compile, upgrade runtime, or save/load round-trip test has been run.

## Batch: Preserve complete installed-item data when the Heart breaks (2026-12-17)

- Audited the Heart destruction path against MSR's ItemIO-backed station/grave storage. The previous drop call rebuilt each world item from only `type`, `stack`, and `prefix`, discarding ModItem and GlobalItem data even though the Heart had preserved it in its save data.
- Verified BunnyLoader's documented `Item.RequestNewItem(IEntitySource, Vector2, Item, NewItemOwnership)` overload: it accepts an Item instance and preserves modded data. Heart destruction now passes the stored Item directly through that overload at the Heart's center.
- The drop remains server/single-player only, matching the existing `Main.netMode != MultiplayerClient` guard. The existing admin reference stores station/grave type IDs only; this MSR correction preserves its richer ItemIO contract instead of downgrading it during destruction.
- Static source checks only. No compile, multiplayer sync, item-drop, or modded-data round-trip test has been run.

## Batch: Prevent Heart destruction from discarding quarantined records (2026-12-17)

- Audited the Heart break path after adding ItemIO quarantine. Active stations and gravestones are dropped as world Items, but unresolved raw records cannot be reconstructed into an Item until their original mod/content is available.
- Found that breaking the Heart would otherwise destroy its TileEntity and discard `recovery_stations` / `recovery_graves` records. Storage Unit already prevents breaking while any active or quarantined slots remain; Heart now follows the same fail-closed preservation rule for unresolved station/grave records.
- Added `HasQuarantinedRecords` to the Heart and a `CanKillTile` guard that resolves the 2x2 object's top-left TileEntity. Once the missing content is available and records load as active Items, the normal Item-preserving drop path can run.
- This is a deliberate safety extension over admin's lossy unresolved-ID behavior. No recovery token or UI was added; the UI remains deferred.
- Static source checks only. No tile-break, missing-mod reload, or save/load runtime test has been run.

## Branch
- Working branch: `feature/msr-storage-foundation`
- Base: current `main` at the start of Phase 1.
- `main` is not modified by implementation work.

## Phase 1 - Storage Foundation

### Implemented in source (not yet build-verified)
- [x] Storage tier capacity table: 40, 80, 120, 160, 240, 320, 640 slots.
- [x] Storage Unit TileEntity with tier, inactive state, slot inventory, and ItemIO-based save/load.
- [x] Per-entry exception isolation during item load.
- [x] Storage Heart TileEntity coordinator.
- [x] Admin-style network architecture: `StorageNetworkScan` performs four-neighbour cell discovery and owner summarization; `StorageNetwork.Resolve` resolves summarized owners to Heart/Unit entities and Access/Crafting positions.
- [x] Network validation requires exactly one Heart; a truncated scan is rejected rather than exposing a partial network.
- [x] Storage placement rejects a component that would connect two Hearts, matching original `StorageComponent.CanPlace`.
- [x] Network discovery recognizes the same five node kinds as admin: Heart, Unit, Connector, Access, and Crafting. Storage Component is material-only; no StorageComponentTile exists.
- [x] Access/Crafting positions are recorded and active Storage Units are resolved in stable world-coordinate order.
- [x] Non-empty Storage Units cannot be broken through any clicked cell of the 2x2 tile (top-left entity coordinate normalization).

### Known incomplete work
- [ ] Build/compile against the exact BunnyLoader version.
- [ ] Runtime placement and TileEntity lifecycle (including validation that advanced item placement initializes the correct tier).
- [ ] Save/load round-trip on device.
- [x] Conservative stack merge: explicit type/prefix checks, BunnyLoader `ItemLoader.CanStack`, and normalized full `ItemIO` identity must all agree. The transfer uses BunnyLoader `ItemLoader.StackItems` with `infiniteSource: true`, so native stack hooks run while source quantity remains under Heart-level accounting. Merging is disabled when identity serialization throws.
- [x] Storage Unit insertion fills compatible existing stacks before allocating new slots and returns an accepted count. Reaching slot-count capacity does not block topping up existing partial stacks; it only blocks creation of new slots.
- [x] Storage Heart distributes a source Item across active connected units and preserves unaccepted remainder.
- [x] Per-unit deposit staging: clone the complete unit inventory, apply merge hooks and new-slot cloning to detached Items, then commit by swapping the inventory-list reference only after the whole insertion succeeds. A staging exception returns zero and leaves the live unit inventory unchanged.
- [ ] Runtime exception-injection and multi-unit tests to confirm no loss/duplication, including third-party hooks with external side effects.
- [x] Storage Upgrade item definitions and tier-to-upgrade mapping.
- [x] In-place Storage Unit upgrade interaction: hold matching Upgrade Item and tap/right-click a Storage Unit connected to a valid Heart network.
- [x] Upgrade mutates the existing TileEntity tier/style without replacing its ItemIO-backed inventory; item consumption occurs only after the tier/frame transition succeeds.
- [ ] Heart destruction/drop behavior.
- [ ] Connector and multi-tile adjacency behavior in-game.
- [ ] Item recovery/quarantine for malformed save entries.
- [x] First-pass Storage Access UI: opens from the access tile, lists stored identities, supports Deposit All, and withdraws one/full stacks into the main inventory.
- [ ] Original UI asset skin/item icons, search, filtering, sorting, cursor withdrawal, inventory tab, crafting UI, and mobile touch tests.

## Evidence labels
- SOURCE VERIFIED: API/pattern found in BunnyLoader source or selected reference.
- COMPILE VERIFIED: built against the exact target toolchain.
- RUNTIME TESTED: exercised in BunnyLoader in-game.
- SAVE/LOAD VERIFIED: world restart round-trip confirmed without loss or duplication.

No implementation in this branch is currently marked COMPILE VERIFIED or RUNTIME TESTED.

## SUPERSEDED - Phase 1 tier upgrade slice (2026-12-16)

> Historical note: the recipe-conversion item progression described below was replaced by the admin-style single-item, in-place upgrade model documented later.

- Added six upgrade item definitions with original recipes: Demonite, Crimtane, Hellstone, Hallowed, Blue Chlorophyte and Luminite.
- Added the Terra upgrade item texture/type, but its recipe is intentionally blocked until the original Radiant Jewel material is ported. No substitute ingredient was invented.
- Storage Unit tier progression is represented by crafting the next tier item from the previous tier item plus its matching Upgrade item; no in-place entity upgrade method remains.
- Demonite and Crimtane both target tier 1 (80 slots), matching the original branching progression.
- At the time of this initial slice, upgrade interaction and framing were pending; they are implemented in the following tier-style slice. No build or runtime verification.

## SUPERSEDED - Phase 1 Storage Unit tier styles (2026-12-16)

> Historical note: the eight tier-specific placeable item classes and item-style-derived tier initialization described below were removed by the single-item admin-parity correction.

- Added tier-specific placeable item variants for Basic, Demonite, Crimtane, Hellstone, Hallowed, Blue Chlorophyte, Luminite and Terra.
- Added original sprite rows 0 through 7 and the six-column state layout: empty/partial/full, followed by inactive empty/partial/full. Capacity tier IDs are separate from sprite rows because Demonite and Crimtane share 80 slots but use rows 1 and 2.
- Storage Unit inventory mutations refresh the four tile frames. Tier changes can be applied in place to an existing connected unit; the TileEntity and its stored Item instances remain in place.
- Removed the in-place right-click upgrade path. Original Magic Storage advances tiers by crafting the next Storage Unit item from the previous tier plus its matching Upgrade item.
- Storage Unit drops are registered by original tile style so an empty upgraded unit returns its matching tier item.
- Entity initialization reads the placed tile style row, so directly placing an advanced tier item sets the correct capacity and sprite identity. Both are persisted; tile style is reconciled during entity updates.
- Added original conversion recipes: Basic branches to Demonite or Crimtane; both branches converge at Hellstone; subsequent tiers continue Hallowed -> Blue Chlorophyte -> Luminite -> Terra.
- Terra remains craft-gated because its original Radiant Jewel ingredient is not yet implemented.
- No multiplayer behavior is claimed. No build, package, in-game placement, break/drop, upgrade, or save/load test has been run.

## Phase 1 - Network discovery integration (2026-12-16)

- Network discovery recognizes the admin reference's five node kinds: Heart, Storage Unit, Connector, Storage Access, and Crafting Unit.
- Generic `StorageComponentTile` has been removed; Storage Component is a non-placeable crafting material matching the admin reference.
- Access and Crafting Unit top-left positions are captured for UI/crafting integration.
- Active Storage Units are resolved in stable Y-then-X world-coordinate order so deposit distribution does not depend on incidental dictionary enumeration.
- Connector remains a passive 1x1 bridge; Heart, Storage Unit, Storage Access, and Crafting Unit owners are collapsed through `TileObjectData.TopLeft`.
- This remains source-level implementation only. No build, placement, connector adjacency, save/load reconstruction, or in-game test has been run.

## Phase 1 - Admin-style network architecture (2026-12-16)

- Split network discovery from entity resolution to mirror the admin reference's `NetworkScan` / `NetworkAccess` separation.
- Added `StorageNetworkScan.Scan`: four-neighbour breadth-first discovery over storage tile cells with a 6000-cell limit.
- Added `StorageNetworkScan.Summarize`: collapses discovered cells to one owner per multi-tile using `TileObjectData.TopLeft`, then groups owners by node kind and validates the Heart count.
- `StorageNetwork.Resolve` now performs the entity-resolution role: resolves the Heart, Storage Units, Access nodes, and Crafting nodes from the summary.
- Retained MSR-specific integrity protections: truncated scans fail closed; missing or invalid Storage Unit entities invalidate the network rather than silently omitting their inventory; active units remain sorted Y-then-X for deterministic deposit distribution.
- This mirrors the admin's discovery/resolution architecture and five recognized node kinds, without adopting its reduced item storage model or permissive missing-unit handling.
- Source changes only. No compile, in-game, save/load, or connector-adjacency test has been run.

## Phase 1 - Deposit transaction source audit (2026-12-16)

- Compared original `TEStorageUnit.DepositToItemCollection` behavior with the current MSR insertion and Heart distribution paths.
- Compared admin `Transfer.DepositSlot` as a BunnyLoader-side transfer-flow reference; retained full Item instances/ItemIO data rather than adopting its reduced inventory-entry model.
- Confirmed in source that existing stacks are considered before new slots, active units are traversed in deterministic order, and unaccepted remainder stays on the source Item.
- Added `audits/DEPOSIT_TRANSACTION_AUDIT.md` with edge cases and explicit exception-atomicity requirements.
- Deposit is source-implemented but not yet proven loss/duplication-safe. No compile, runtime, save/load, or device tests have been run.


## Phase 1 - Native item stack transfer (2026-12-16)

- Replaced the manual `ItemLoader.OnStack` + destination stack increment with BunnyLoader's `ItemLoader.StackItems` API.
- Uses `infiniteSource: true` and an explicit transfer limit. This lets the native stack operation run the destination's stack hooks and update the destination while MSR retains ownership of source remainder accounting at the Heart level.
- Uses the API's returned `numTransferred` value instead of assuming the planned amount was accepted.
- Verified the method signature and documented behavior against BunnyLoader's generated API reference. This is API-reference verification, not compile verification.
- Runtime tests for custom ModItem/GlobalItem hooks, exceptions, and multi-unit deposits remain pending.


## Phase 1 - Exception-atomic deposit staging (2026-12-16)

- Reworked `StorageUnitEntity.Insert` to stage the entire unit inventory in detached Item clones.
- Existing-stack compatibility checks, native `ItemLoader.StackItems` hooks, and new-slot cloning now operate only on staged objects.
- The live inventory is committed by replacing the list reference only after all staging work completes. Any exception before commit returns zero and leaves the unit's original inventory intact.
- The source Item passed into native stack hooks is a detached clone. Heart-level source reduction remains after each unit reports a committed accepted count.
- Tile framing is treated as cosmetic after commit; a framing exception is contained so a successful inventory commit is not reported as a failed deposit.
- This is source-level exception containment, not proof of runtime safety. External side effects performed by arbitrary third-party hooks cannot be rolled back by MSR. Runtime exception injection, multi-unit tests, build, and save/load tests remain pending.

- Follow-up edge-case fix: removed the early `IsFull` rejection from insertion. A unit whose slot list is at capacity can still have partially filled stacks, and original Magic Storage tops those up before considering free-slot capacity.


## Phase 1 - Withdraw transaction source audit (2026-12-16)

- Compared original `TEStorageHeart.Withdraw` and `TEStorageUnit.WithdrawFromItemCollection` semantics, including reverse slot traversal, item identity, favorite retention, and aggregation of quantities from multiple units.
- Compared admin `Transfer.Withdraw` as a flow reference. Its reduced type/prefix/stack inventory model was not adopted.
- Added network-level staged extraction returning one detached full Item stack. All affected unit snapshots are committed only after clone, identity, and native stack-hook work completes.
- Player inventory insertion remains a separate pending transaction. The current method returns the extracted Item to its caller and does not mutate player inventory.
- No compile, runtime, exception-injection, save/load, or device test has been run.


## Phase 1 - Inventory-safe withdrawal integration (2026-12-16)

- Added `StorageHeartEntity.TryWithdrawToInventory` for the first 50 main inventory slots.
- The method stages detached storage-unit snapshots and detached player inventory item clones before committing either side.
- Compatible inventory stacks are topped up first through BunnyLoader `ItemLoader.StackItems`; new stacks are cloned into empty slots afterward.
- If the full requested extraction cannot fit, the method returns false and does not commit storage or inventory changes. Coin/ammo slots and the mouse cursor are outside this method.
- Corrected item-handle checks to use BunnyLoader's `Item.IsNull` semantics instead of nullable-reference checks; blank return values use `Item.New()`.
- Source verified against BunnyLoader repository commit `fa05333f0496e670cf02bc36c73318019d061112`. This is not compile verification.
- Build, inventory-full runtime test, stack-hook test, exception injection, and save/load tests remain pending.


## Phase 1 - First Storage Access UI slice (2026-12-16)

- Added a client-only `StorageAccessUISystem` using BunnyLoader's ExampleMod `UserInterface` / `UIState` lifecycle and interface layer pattern.
- Right-clicking a connected Storage Access tile now resolves the network and opens the screen.
- Added a paged, touch-interactive text list of stored item identities; matching uses the full MSR stack identity helper.
- Left-click withdraws up to one max stack into the first 50 main inventory slots; right-click withdraws one. Both use the staged Heart transaction, so a full inventory leaves storage unchanged.
- Added Deposit All for non-favorited items in the first 50 main inventory slots; unaccepted remainder stays in the player's original slot.
- This is deliberately a first-pass functional UI. Item icons/original UI skin, search, filtering, sorting, cursor withdrawal, inventory tab, and crafting UI remain pending.
- No compile, in-game, mobile touch, save/load, or performance test has been run.


## Phase 1 - Network integrity and placement parity (2026-12-16)

- Compared original `StorageComponent.CanPlace` and `TEStorageComponent.AdjacentComponents` with the MSR scanner and the admin BunnyLoader reference. Original source is authoritative for the single-Heart restriction; the admin implementation does not include that restriction.
- Historical placement note: the generic Storage Component tile hook described here was removed in the admin-parity correction below; Storage Component is now a crafting material only.
- SUPERSEDED: a generic `StorageComponentTile` was briefly added to network traversal; the admin-parity correction below removes the tile entirely and makes Storage Component material-only.
- Preserved connector-specific 1x1 adjacency offsets and original 2x2 owner normalization in the placement guard.
- Static source changes only. Compile and in-game bridge/placement tests remain pending.


## In-place Storage Unit upgrade restoration (2026-12-16)

- Re-inspected admin reference `Content/Tiles/StorageTiles.cs`, `Content/TileEntities/StorageEntities.cs` and `Common/Storage/StorageDefs.cs`. The admin checks the held Upgrade Item and required tier, calls `SetTier` on the existing entity, then consumes one item.
- Restored the same interaction pattern in MSR: hold the matching Upgrade Item and right-click/tap a Storage Unit.
- MSR additionally requires the unit to resolve into a valid network with exactly one connected Storage Heart, as requested for this project. Inactive units remain eligible because the network scan still sees them.
- Added `StorageUnitEntity.TryUpgradeTo` to change tier/style on the existing entity. The `items` list is not cloned, cleared, serialized, or replaced; only tier/style and tile frames change.
- Upgrade item consumption happens only after validation and successful frame transition. Failed validation/transition consumes nothing.
- This interaction intentionally follows the admin BunnyLoader reference, not the original tModLoader recipe-only progression. The original source and admin adaptation differ here; the project decision is to use the admin-style in-place behavior.
- Source changes only. Build, in-game tap/held-item behavior, every tier branch, item preservation, and save/load round-trip remain unverified.

## Admin-parity correction - single Storage Unit item (2026-12-16)

- Re-audited admin Content/Items/StorageBlocks.cs, Content/Tiles/StorageTiles.cs, Content/TileEntities/StorageEntities.cs, and Common/Storage/StorageDefs.cs.
- Replaced eight tier-specific MSR placeable item classes with one StorageUnitItem, using the admin's generic item recipe/defaults.
- Every placed unit now drops the same generic StorageUnitItem; a non-empty unit remains protected from breaking, matching the admin's safe removal behavior.
- StorageUnitEntity.Tier is now the sole authority for capacity progression. Tier is no longer inferred from tile frame rows or item placeStyle.
- StorageUnitFraming derives the visual tier row from the entity. Network resolution validates the tile/entity position but never overwrites tier from visual frames.
- Upgrade Items still represent progression materials. Demonite and Crimtane Upgrade Items both target the shared 80-slot tier; subsequent upgrades advance one tier at a time.
- Existing MSR saves retain their persisted tier; the old style field is ignored during load. Legacy tier-specific item classes are removed from the mod source.
- This is an intentional admin-reference behavior choice. Original tModLoader Magic Storage has separate tier-specific item classes and recipe progression; MSR follows the BunnyLoader admin's one-item/in-place-upgrade model.
- Source edits only. No build, runtime placement/drop/upgrade, or save/load round-trip has been run.\n## Admin-parity correction - Storage Component is material-only (2026-12-16)\n\n- Admin Content/Items/StorageBlocks.cs defines StorageComponent as a non-placeable ModItem with 24x24 dimensions, 9999 max stack, and value 4000; it has no tile or network behavior.\n- MSR StorageComponentItem now follows that behavior and is no longer derived from CorePlaceableItem.\n- Removed StorageComponentTile and removed it from the placement graph. The network and placement graphs now contain only Heart, Storage Unit, Connector, Storage Access, and Crafting Unit.\n- This intentionally follows the BunnyLoader admin reference rather than the original tModLoader component tile implementation.\n- Source edits only; build and in-game recipe/inventory validation remain pending.\n## Admin-parity correction - Storage Unit upgrade registry and interaction (2026-12-16)\n\n- Added StorageUpgradeRegistry as the MSR equivalent of admin StorageDefs.Upgrades, with explicit required tier and target tier for every Upgrade Item.\n- Demonite and Crimtane both require Basic and produce the shared 80-slot tier; later upgrades require the immediately preceding tier.\n- StorageUnitTile.RightClick now uses the central registry and matches admin interaction: right-click/tap the unit while holding the matching upgrade, preserve the existing TileEntity inventory, then consume one upgrade only after a successful tier/frame change.\n- Removed the Heart-network prerequisite from upgrade interaction. Admin StorageUnitTile upgrades a unit based on its tier and does not require it to be connected to a Heart. Network discovery still includes inactive units.\n- Non-upgrade interaction now reports the canonical tier name and used/capacity count. Admin-only UnitTools (deactivator, extractor, and Storage Core) remain excluded from the agreed five-component scope.\n- All Storage Upgrade items now use admin defaults: 26x26, max stack 99, value 50000, Light Red rarity. Hallowed recipe station now matches admin Anvils.\n- Terra Upgrade recipe remains unavailable because the Radiant Jewel dependency has not been ported; no substitute ingredient was invented.\n- StorageUnitFraming now validates all four 2x2 cells before mutating frames, so a partial/missing tile cannot be treated as a successful upgrade.\n- Source edits only. No build or in-game test has been run.

## Phase 1 - Storage Heart station persistence and destruction recovery (2026-12-16)

- Audited admin `StorageHeartEntity`, `StorageHeartTile.KillMultiTile`, `StorageUIState.Actions`, and original `TECraftingAccess` persistence. Admin stores installed crafting stations and grave markers on the Heart, serializes them, and drops them when the Heart is destroyed.
- Added Heart-owned station and gravestone collections to MSR, using full `ItemIO.Save/Load` records rather than reducing entries to item type IDs. This preserves full item data to the extent supported by BunnyLoader's ItemIO implementation.
- Added bounded load recovery: up to 24 station entries and 7 gravestone entries are restored; an invalid individual entry does not abort loading the Heart.
- Heart destruction now returns installed station and gravestone items before removing the TileEntity, matching the admin lifecycle and preventing silent loss.
- Added UI-independent Heart operations to install one unique station, install up to seven gravestones from a stack, and remove an installed station/gravestone while returning a complete cloned Item. The caller remains responsible for classifying valid station/grave items; UI wiring is deferred.
- Source changes only. No build, in-game destruction/drop, or save/load round-trip has been run.


## Crafting foundation - staged multi-unit ingredient reservation (2026-12-16)

- Audited admin `Common/Storage/Recipes.cs`, `Common/Storage/Transfer.cs`, `Common/UI/StorageUIState.Actions.cs`, and `StorageUIState.Session.cs`.
- Confirmed admin crafting evaluates recipe ingredients, required station tiles, and environment conditions separately. Its material pool takes from the connected storage group first, then the player inventory; failed partial takes are returned through the pool log.
- Confirmed installed crafting stations and gravestones are owned by the Heart. Nearby world stations and station items stored in the network also contribute to recipe station availability in the admin implementation.
- Added `StorageHeartEntity.TryReserveCraftingMaterials`: accepts aggregated item-type requirements, scans every active connected Storage Unit, stages complete Item clones, and returns detached ingredient stacks. It requires at least one connected Crafting Unit.
- The new `CraftingMaterialReservation` does not mutate live storage until `Commit()`. If planning fails or the caller abandons the reservation, storage remains unchanged. This gives the future recipe executor a safe point to run recipe/output preparation before committing ingredient removal.
- This is the storage-side reservation foundation only. Recipe enumeration/evaluation, BunnyLoader recipe hooks, player-inventory fallback, output delivery, and UI integration are not yet implemented.
- Admin reference audit warns that its custom recipe pipeline is not full original Magic Storage parity. The BunnyLoader API/source must be checked before wiring the recipe engine; no unsupported recipe API has been assumed.
- Source changes only. No compile or in-game test has been run.


## Batch: Recipe Evaluator foundation (2026-12-17)

- Added `Storage/RecipeEvaluator.cs`.
- Enumerates the live `Main.recipe` table up to `Recipe.numRecipes`, skips invalid results, and records recipe index/enabled state.
- Uses BunnyLoader `Recipe.RequiredItemEntry.Matches(itemType)` over `requiredItemQuickLookup`, so Recipe Groups match their valid item members rather than only the placeholder ID.
- Plans ingredient availability from every active connected Storage Unit first, then the player's first 50 inventory slots, matching the admin reference's `Transfer.Pools.Take` ordering.
- Prevents double-counting when multiple recipe ingredients or overlapping groups compete for the same stack by decrementing detached per-slot availability during planning.
- Station evaluation adds station tile IDs from Heart-installed station items and station items stored anywhere in the connected network, while retaining the player's current world adjacency. It restores the original `player.adjTile` values after the check.
- Environment evaluation uses BunnyLoader's recipe environment check and `RecipeLoader.RecipeAvailable`; a complete seven-gravestone set installed in the Heart temporarily satisfies the player's graveyard flag during evaluation, then restores it.
- Consumption callbacks are intentionally not run during list evaluation: they may be random (e.g. Alchemy) and must be evaluated once at actual craft time. Craft-time callback execution/output delivery remains a later batch.
- Added per-Storage-Unit inventory revisions. Insert, withdraw, load, and snapshot commits advance the revision.
- Crafting reservations and normal withdrawal plans now capture expected revisions and validate every participating unit before committing any snapshot. A stale plan fails without replacing newer inventory state; inventory-to-player withdrawal commits storage before applying the already-staged player inventory slots.
- This batch is source-only. No compile, in-game, save/load, duplication, or loss tests have been run.

## Batch: Recipe evaluator environment parity and transaction guard (2026-12-17)

- Added original Magic Storage station equivalences for Glass Kiln/Hellforge, Adamantite Forge, Mythril Anvil, Bewitching Table/Tables2, and Alchemy Table.
- Station evaluation now applies the verified ModTile.AdjTiles lists directly. The unavailable TileLoader.AdjTiles helper was deliberately not used.
- Stored and Heart-installed environment items are considered during environment checks. Water/Lava/Honey Buckets provide their corresponding adjacency flags; BunnyLoader's exposed CountsAsLavaForCrafting and CountsAsHoneyForCrafting tile sets are honored.
- A complete seven-gravestone Heart set satisfies Graveyard and Tombstones adjacency. Player environment flags are restored after evaluation.
- BunnyLoader's inspected TileID.Sets does not expose the original tModLoader water/shimmer source sets. Those behaviors are not guessed; stored water buckets are supported, while water-source tile and shimmer-source emulation remain explicit limitations.
- Completed StorageUnitEntity.CommitInventorySnapshot: rejects null/stale snapshots, increments the inventory revision, and returns true after a successful commit. Heart withdrawal commits validate every participating unit before applying snapshots, and storage is committed before staged player inventory writes.
- Source-only. No compile, in-game, save/load, or transaction exception test has been run.

- Follow-up parity detail: the MSR Crafting Unit tile itself is included in supplemental recipe adjacency, matching the admin reference's unconditional CraftingAccess tile flag.

## Batch: Recipe execution transaction foundation (2026-12-17)

- Added `Storage/RecipeExecution.cs` with a batch crafting entry point for registered BunnyLoader recipes.
- Crafting re-evaluates recipe validity, disabled state, connected Crafting Unit, station requirements, environment conditions, and `RecipeAvailable` immediately before staging.
- Each craft evaluates `Recipe.GetIngredientCraftingDiscount(player, requirement)` while the Heart/network station and environment context is temporarily applied. This invokes BunnyLoader `AddConsumeIngredientCallback` behavior, including Alchemy Table discounts, per craft.
- Ingredient matching uses `RequiredItemEntry.Matches`, so Recipe Groups are supported. Consumption order matches admin `Transfer.Pools`: all connected Storage Units first, then the player's main inventory.
- Storage Unit inventories and the player's main inventory are cloned and staged. No live ingredient stack is changed unless all requested crafts have sufficient ingredients and output items can be staged. Storage revisions and player slot type/stack/prefix/favorite values are checked before commit.
- After storage/player ingredient commits, each staged result is passed to verified BunnyLoader `Main.CraftItem_GrantItem`, which runs Recipe `OnCraft` callbacks, `ModItem.OnCraft`, `ItemLoader.OnCreated`, and normal game result delivery.
- Known BunnyLoader limitation from inspected `RecipeLoader.CraftItem_GrantItem`: its `consumedItems` callback list is created empty and is not populated before `OnCraft` callbacks. Custom callbacks that depend on the consumed-items list cannot receive accurate consumed-item details through this public entry point. No private API or hook was invented to bypass that limitation.
- A failure during output delivery after ingredient commit is reported as partial delivery; no unsafe rollback is attempted after mod callbacks have run.
- Source-only. No compile, in-game, multi-craft, callback, save/load, or failure-injection tests have been run.

## Batch: Craft transaction commit hardening (2026-12-17)

- Centralized multi-unit inventory snapshot commits in `StorageHeartEntity.TryCommitInventorySnapshots`; it rejects empty plans, null units/snapshots, duplicate unit entries, and stale revisions before applying any snapshot.
- Crafting, Heart crafting reservations, and Heart withdrawals now use the same preflight-and-commit path. The unit commit operation swaps its inventory list, increments its revision, and contains tile-frame failures so cosmetic framing cannot interrupt the inventory commit.
- The transaction relies on BunnyLoader's normal single-player main-thread execution model: no other inventory mutation is expected to interleave between preflight and the synchronous list swaps. This is not a cross-thread lock and must be revisited before any asynchronous or multiplayer crafting path.
- Fixed player inventory stale-plan detection: the previous check retained Item references, which could reflect in-place mutations made by a recipe callback. Crafting now captures scalar slot fingerprints before callbacks and compares current type, stack, prefix, and favorite state against those immutable values before commit.
- This fingerprint detects common inventory mutations but does not yet fingerprint arbitrary modded Item custom data. Full custom-data concurrency detection remains a limitation; the normal crafting path is synchronous and does not intentionally mutate unrelated inventory slots.
- Re-audited original `CraftingGUI.CraftingHelpers`: original Magic Storage calls `RecipeLoader.ConsumeItem` once for each ingredient attempt, applies the resulting amount before material allocation, then stages withdrawals/results and later performs storage withdraw/deposit. MSR now invokes BunnyLoader's verified `Recipe.GetIngredientCraftingDiscount` per craft in the temporary Heart crafting environment, then stages the corresponding amount.
- Re-audited BunnyLoader `RecipeLoader`: its public `Main.CraftItem_GrantItem` hook runs registered recipe callbacks, `ModItem.OnCraft`, and `ItemLoader.OnCreated`, but the implementation initializes `consumedItems` as an empty list. No public callback-invocation API exists to provide the actual consumed list, so this remains an explicit compatibility limitation.
- No compile, runtime, inventory-full, callback, multi-unit failure-injection, or save/load test has been run.


## Batch: Recipe consumption and output parity audit (2026-12-17)

- Re-audited original `CraftingGUI.CraftingHelpers` and `CraftingGUI.Crafting`, admin `Common/Storage/Transfer.cs`, and BunnyLoader `RecipeLoader`, `Recipe`, `ModItem`, `GlobalItem`, and `ItemLoader`.
- Confirmed recipe ingredient custom-consumption behavior belongs to `RecipeLoader.ConsumeItem` / BunnyLoader `Recipe.GetIngredientCraftingDiscount`; `ModItem.ConsumeItem` and `GlobalItem.ConsumeItem` are item-use hooks and are not the crafting ingredient callback path. MSR keeps using the recipe callback path rather than incorrectly invoking item-use hooks.
- BunnyLoader's public recipe-group discount callback supplies the group's placeholder item type. Original Magic Storage invokes its recipe consumption callback with each concrete candidate item type. The inspected public BunnyLoader API does not expose the callback invocation list or a concrete-type overload, so exact original callback behavior for Recipe Groups cannot currently be reproduced without unsupported internals.
- BunnyLoader's public `Main.CraftItem_GrantItem` pipeline invokes recipe `OnCraft` callbacks, `ModItem.OnCraft`, and `ItemLoader.OnCreated`, then delegates output placement to the game's normal grant behavior. However, the loader constructs the callback's `consumedItems` list empty. This remains a documented limitation; no private hook or reflection workaround was added.
- Original Magic Storage applies `resultItem.Prefix(-1)` to each staged crafted result before its OnCraft processing. MSR now applies the same random-prefix roll to each output before passing it to BunnyLoader's normal craft-grant pipeline.
- Admin `Transfer.MakeDeliver` confirms its simple output policy: fill player inventory, then drop any remainder. MSR intentionally delegates this to the verified BunnyLoader craft-grant entry point instead of reimplementing a type-only delivery path that would lose custom item data.
- BunnyLoader exposes item `CanStack`, `OnStack`, and `SplitStack` hooks for stack merging/splitting, but these are not ingredient-consumption callbacks. MSR's ingredient removal decrements the cloned stack and preserves the remaining Item instance/custom data; it does not merge unlike stacks.
- Source changes only. No build, inventory-full runtime test, modded-item callback test, prefix test, save/load test, or in-game test has been run.


## Batch: Player inventory custom-data fingerprint and minimal commit (2026-12-17)

- Re-audited BunnyLoader `ItemIO.Save`, `ItemLoader.SavedText`, `ModItem.SaveData`, and `GlobalItem.SaveData`. `ItemIO.Save` routes through `ItemLoader.SavedText` for ModItem instances; that pipeline includes opted-in GlobalItem data. For vanilla items, `ItemIO.Save` stores only vanilla identity/prefix/stack/favorite and does not call GlobalItem.SaveData.
- Corrected the immutable player-slot fingerprint to serialize `ItemIO.Save(item)` plus an explicit pass over the item's attached `EntityGlobals`, calling each `GlobalItem.SaveData(item, tag)`. This covers opted-in GlobalItem save data on vanilla and modded items, alongside type/stack/prefix/favorite and `newAndShiny` scalar checks.
- If ModItem or GlobalItem save serialization throws during snapshot or validation, crafting aborts before any ingredient commit. Arbitrary transient fields that a mod does not serialize remain impossible to fingerprint through these public persistence callbacks; this does not cover every in-memory field.
- Changed player inventory commit behavior: only slots from which ingredients were actually consumed are committed. For a partially consumed stack, MSR updates only the live Item's stack count, preserving its existing ModItem/GlobalItem instances and any transient custom fields. A fully consumed stack is turned to air. Unchanged slots are not touched.
- Source-only static audit: 10/10 targeted checks passed. No compile, in-game, inventory-full, custom-item mutation, or save/load test has been run.

- Follow-up hardening: player inventory commit no longer swaps staged Item clones into live slots. It applies only the staged stack result to the already-validated live Item instance, or turns the instance to air when fully consumed. This avoids losing non-serialized runtime custom state on partially consumed modded items.


## Batch: Correct GlobalItem custom-data fingerprint coverage (2026-12-17)

- Source audit found that BunnyLoader `ItemIO.Save` only invokes the ModItem saved-text path for items with a ModItem instance. That saved-text path includes opted-in GlobalItem.SaveData data. Vanilla items with attached GlobalItem instances do not pass through that path.
- Corrected `RecipeExecution` fingerprint capture to explicitly enumerate `Item.EntityGlobals` and call each attached `GlobalItem.SaveData` into a per-global TagCompound. This closes the vanilla-item GlobalItem coverage gap while retaining ItemIO.Save for item identity and ModItem saved data.
- `TagCompound.ToString()` is backed by `TagJson.Write`, so the fingerprint uses serialized tag content rather than the default object type name.
- This still fingerprints only state exposed by SaveData callbacks. Transient fields omitted by a mod's SaveData implementation remain outside the available persistence contract.
- Static source checks: 10/10 passed for explicit global enumeration, SaveData invocation, stable global key, ItemIO retention, constructor/validation use, namespace import, and documentation accuracy. Source-only correction; no compile or in-game tests have been run.


## Batch: Per-craft commit and output isolation (2026-12-17)

- Re-audited BunnyLoader `RecipeLoader.CraftItem_GrantItem`. Its wrapper catches exceptions from recipe `OnCraft`, `ModItem.OnCraft`, and `ItemLoader.OnCreated`, reports them, then calls the original game grant method. The original grant method itself has no public success result; an exception there leaves delivery state uncertain.
- Changed multi-craft execution to call the existing validated single-craft transaction repeatedly. Each craft independently re-evaluates recipe availability, snapshots ingredients, validates player/storage state, commits only that craft's ingredients, then calls the normal BunnyLoader output pipeline.
- If a later craft cannot stage/commit, earlier successful crafts remain completed and the batch stops with a completed-craft count. If output delivery throws, no ingredients for later crafts have been committed. The one craft currently passing through the opaque grant method remains uncertain because BunnyLoader exposes no delivery-success result or safe rollback contract.
- This deliberately trades all-or-nothing batch reservation for bounded per-craft failure impact, matching the fact that each output is delivered separately by the game. No speculative rollback is attempted after callbacks or game delivery have run.
- Static source checks: 11/11 passed for one-at-a-time recursion guard, per-craft re-evaluation, per-craft commit-before-grant order, stop-on-failure, partial count propagation, and retained single-craft path. Source-only; no compile, runtime failure-injection, inventory-full, or in-game test has been run.


## Batch: Storage Unit failure-path recovery (2026-12-17)

- Audited direct Storage Unit mutation paths and the Heart-level multi-unit snapshot commit.
- Found a loss window in `StorageUnitEntity.WithdrawSlot`: it cloned the requested item, mutated the live inventory and incremented its revision, then called tile framing without a guard. If cosmetic framing threw, the caller could fail to receive an item that had already been removed from storage.
- Changed slot withdrawal so inventory removal remains committed and the detached result is returned even if tile framing fails. Framing is explicitly treated as cosmetic and recoverable.
- Hardened `TryUpgradeTo`: frame-application exceptions now trigger tier rollback; a second frame-repair exception cannot override the authoritative restored tier or escape as a half-completed upgrade.
- Rechecked the Heart multi-unit commit path: it preflights all unit references, duplicate entries, snapshots, and expected revisions before any swap. Each unit commit rechecks its revision, swaps the inventory list, increments revision, and catches frame errors. Under the documented synchronous single-player main-thread assumption, no callback runs between preflight and list swaps; this path does not expose a normal partial-commit window.
- Remaining boundary: the Heart commit helper is not a cross-thread lock. Any future asynchronous or multiplayer mutation path must add a real transaction lock/version protocol before reusing it.
- Source-only static checks; no compile, runtime failure-injection, save/load, or in-game test has been run.


## Batch: Persistent ItemIO recovery records (2026-12-17)

- Audited Storage Unit and Storage Heart load/save paths as a combined persistence boundary.
- Found that a corrupt Storage Unit ItemIO entry was caught and skipped, permanently discarding its original serialized record on the next save. Storage Heart station/grave loading had the same issue, and stopped reading entries once the current station/grave limit was reached.
- Storage Units now retain failed or invalid ItemIO compounds in a dedicated `recovery_items` list and write them back on subsequent saves. Valid entries continue loading independently. Over-capacity valid Storage Unit contents remain active and are not truncated.
- Storage Heart now retains failed/invalid station and gravestone records, plus valid records beyond current active limits, in `recovery_stations` and `recovery_graves`. These raw compounds are carried forward across later saves rather than silently discarded.
- Bumped Storage Unit schema to 2 and Heart schema to 3. Existing saves remain readable because missing recovery lists are treated as empty and existing active list keys are unchanged.
- Recovery is preservation, not automatic repair: quarantined records are not exposed as active items or dropped into the world. A future explicit recovery UI/tool and validation path is still required before safely restoring them.
- If the recovery list container itself is malformed, the loader cannot safely enumerate its records; the failure is contained and documented rather than guessed.
- Source-only static checks; no compile, serialization round-trip, corrupted-save injection, or in-game save/load test has been run.

## Batch: Admin persistence and slot-capacity parity (2026-12-17)

- Rechecked admin `ItemStore.LoadSave`: valid saved slots are all restored, and the internal capacity expands to at least the saved slot count. `SetCapacity` also preserves occupied slots when changing tiers.
- MSR Storage Units now keep an internal slot limit that expands to the restored item count and is raised safely on successful tier upgrades. New deposits can use the expanded slots instead of preserving over-capacity entries while silently refusing to refill them.
- Rechecked admin `StorageHeartEntity.LoadData`: it restores every resolvable saved station and grave ID; station/grave limits constrain new installation, not loading existing saved contents. MSR now follows that behavior and still retains unresolved ItemIO records separately.
- Existing MSR ItemIO serialization remains in place because it preserves richer modded Item data than the admin's type/prefix/stack records. BunnyLoader ItemIO.Load returns an air item when a referenced mod item cannot be found, so unresolved raw records must remain preserved until that mod is available again.
- Static source review only. No compile, save/load round-trip, or in-game test has been run.

## Batch: Admin StorageGroup insertion and network capacity parity (2026-12-17)

- Ported the admin `StorageGroup.Insert` two-pass ordering into MSR: every active connected Storage Unit receives compatible-stack top-ups first; only after that pass completes does the Heart allocate new slots across the network. This prevents an early unit from consuming empty slots while later units still contain matching partial stacks.
- Split Storage Unit insertion into `TopUp` and `AddNewSlots`, retaining MSR's detached Item snapshots, BunnyLoader `ItemLoader.StackItems` hooks, custom Item data, revision increments, and guarded cosmetic framing. The compatibility `Insert` wrapper keeps its non-mutating source contract.
- Added effective slot capacity as the maximum of the tier capacity and restored internal slot capacity. Network totals/fullness now account for expanded saved capacity, and Storage Unit status text reports the effective value.
- Heart station installation now reserves its 24 slots for unresolved quarantined station records, matching admin `StationSlotsFree` / `LostStations` behavior. Gravestone installation similarly reserves the seven positions for preserved unresolved records to avoid silently exceeding the intended set.
- Rechecked admin network behavior: MSR retains the same four-neighbour flood fill, owner collapse, exactly-one-Heart validation, inactive-unit exclusion, and 6000-cell cap. MSR intentionally fails closed when a placed Storage Unit entity/tile is missing instead of silently omitting it as admin does.
- UI remains untouched in this batch; the current placeholder UI is not being treated as the target design. The later UI will be built around original Magic Storage behavior and MSR's item/tile IDs.
- Static source checks only. No compile, game runtime, save migration, or inventory stress test has been run.

- Follow-up transfer parity: Heart withdrawal now calculates room across the player's main inventory (compatible existing stacks plus empty slots) and caps extraction to that room, matching admin `Transfer.Withdraw` instead of rejecting every partial fit. Identity/stack-hook failures abort before storage is committed. The existing staged inventory + storage revision transaction remains intact.
- Persistence slot accounting correction: unresolved/quarantined Storage Unit records now count as occupied slots for fullness, used-slot totals, break protection, restored capacity, and future deposit allocation. This adapts admin `StoredSlot { Type = -1, Id }` semantics without discarding MSR's original ItemIO payload.


## Admin player-transfer parity batch (2026-12-17)

Ported the next non-UI transfer operations from admin `Common/Storage/Transfer.cs` into `StorageHeartEntity`:

- `DepositAllFromInventory` scans the player's first 50 main inventory slots, skips favorited/empty items, and deposits what fits. Unaccepted remainder stays in its original inventory slot.
- `QuickStackFromInventory` only considers item types already present in the connected network, matching admin `StorageGroup.Count(type)` eligibility. Actual insertion still uses MSR's stricter complete Item identity and BunnyLoader stack hooks, so incompatible prefixes/custom data are not merged.
- `WithdrawAllToInventory` snapshots stored stacks and repeatedly uses the existing partial-fit inventory withdrawal transaction. It stops for each stack when no compatible room remains; storage contents that do not fit remain stored.
- The transfer methods are core APIs only. The current placeholder UI was not expanded; the planned original-style custom UI remains a separate later stage.
- Similar Stack category mode is not ported in this batch because MSR does not yet have the admin catalog's verified item-category metadata layer. No category mapping was invented.

Validation: source-level checks only. No compile or in-game test was run.


## Admin Similar Stack transfer parity (2026-12-17)

Added `StorageHeartEntity.SimilarStackFromInventory(Player, Func<int, string>)`, following admin `Transfer.SimilarStack` ordering and eligibility:

- Runs exact Quick Stack first.
- Builds the represented category set from the now-updated connected storage contents.
- Excludes empty categories and `Misc`.
- Deposits non-favorited items from the first 50 main inventory slots when their category is represented in storage.
- Reuses MSR's existing `Deposit` and full Item identity checks for actual stack insertion.
- Category lookup is injected rather than guessed. The admin `ItemMetaCache` implementation is not present in the selected admin-reference source set, so a Terraria category classifier still needs to be ported/verified before wiring this into UI.

Validation: source-level checks only. No compile or in-game test was run.


## Admin transfer range and stack-mode parity (2026-12-17)

- Corrected Deposit All, Quick Stack, and Similar Stack to scan inventory slots 10-49, matching admin `StorageDefs.DepositFirstSlot/DepositLastSlot`. The hotbar (slots 0-9) is no longer swept into bulk transfers.
- Added `StorageStackMode` with the admin's manual Quick/Similar toggle semantics (`FollowsGame=false`, `IsSimilar`, `ToggleSimilar`).
- Added `StorageHeartEntity.StackInventoryFromPlayer` as the single mode-aware entry point. Quick mode uses exact type eligibility; Similar mode requires an explicit category resolver and fails closed if one is unavailable.
- Similar Stack retains admin ordering: exact Quick Stack first, then category-matched non-favorited items, excluding `Misc`.
- The category metadata provider itself is still not ported: the selected admin reference includes the transfer callback contract and Catalog data shape, but not the implementation of `ItemMetaCache`. The original tML item-filter system has cross-mod dependencies and cannot be substituted blindly with a guessed category map.
- Withdraw All and ordinary withdrawals continue to use the first 50 main inventory slots, matching the separate withdrawal behavior. Only bulk deposit/stack operations use the admin's 10-49 range.

Validation: source-level checks only. No compile, in-game, or save/load test was run.


## Batch: Storage Core Pour parity correction (2026-12-17)

- Rechecked admin StorageUnitTools: Pour requires a non-empty Core, an empty destination Storage Unit, and enough destination capacity. It does not reject a destination solely because its tier differs from the Core's tier.
- Removed MSR's extra core.Tier == unit.Tier restriction. A Core can now be poured into any empty Storage Unit whose capacity can hold its saved slot count, matching the admin interaction contract.
- Kept MSR's stronger ItemIO restoration staging, invalid-record rejection, revision-checked inventory commit, and consume-the-Core-only-after-success behavior. These safeguards preserve data without changing admin eligibility rules.
- Extraction still creates the Core type associated with the source unit's tier.
- Source-level checks: tier equality guard absent; empty-unit and capacity checks, staged ItemIO load, revision commit, and post-commit Core consumption remain. No compile or in-game test has been run.
