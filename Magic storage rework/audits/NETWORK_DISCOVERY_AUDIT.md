# Network Discovery Audit

Date: 2026-12-16  
Branch: `feature/msr-storage-foundation`  
Scope: single-player local network discovery for the five MSR core components and Storage Unit foundation.

## Sources compared

### Original Magic Storage

- `Magic storage source code/original/Components/TEStorageComponent.cs`
  - `AdjacentComponents` explores adjacent storage components and Connector tiles.
  - Connector uses 1x1 neighbor offsets; other components use multi-tile neighbor offsets.
  - `FindStorageCenter` searches the connected component graph for the center.
  - `SearchAndRefreshNetwork` and `TEStorageCenter.ResetAndSearch` rebuild component membership after placement/removal.
- `Magic storage source code/original/Components/TEStorageCenter.cs`
  - `ConnectedComponentManager` tracks component type and location, resolves linked component entities, and validates the one-center relationship.
  - Storage units are collected separately from Access and Crafting Access components.
- `Magic storage source code/original/Components/TEStorageHeart.cs`
  - `GetStorageUnits` obtains connected Storage Unit entities from the component manager.
  - `GetStoredItems` aggregates items across all resolved storage units.
  - Deposit first attempts compatible existing stacks, then uses free slots in active units.
- `Magic storage source code/original/Components/TEStorageUnit.cs`
  - Capacity comes from the actual tier definition.
  - Inactive units are excluded from normal deposits and network destinations.
  - Unit fullness and inactive state are represented independently from its stored item list.

### Admin BunnyLoader reference

- `Magic storage source code/admin-reference/Common/Storage/NetworkScan.cs`
  - Uses four-neighbor flood fill, a configurable scan limit, and a separate owner-collapse pass for multi-tile components.
- `Magic storage source code/admin-reference/Common/Game/NetworkAccess.cs`
  - Its tile-kind map explicitly includes Heart, Unit, Connector, Storage Access, and Crafting Access.
  - It resolves a single Heart and collects active Unit entities.
  - It exposes Access/Crafting presence separately from Storage Unit inventory.
- `Magic storage source code/admin-reference/Content/TileEntities/StorageEntities.cs`
  - Demonstrates the admin's Heart/Unit TileEntity patterns. Its ItemStore serialization is not adopted; MSR continues using full ItemIO data.
- `Magic storage source code/admin-reference/ADMIN_REFERENCE_AUDIT.md`
  - Confirms NetworkScan/NetworkAccess are useful implementation references, not a final implementation to copy blindly.

### BunnyLoader / project API boundary

- The current MSR implementation uses the same existing BunnyLoader-facing patterns already present in the branch: `WorldGen.InWorld`, `Main.tile`, `ModContent.TileType<T>()`, `TileObjectData.TopLeft`, and `TileEntity.TryGet<T>()`.
- This change introduces no new external API symbol.
- Source/API compatibility is not equivalent to compile or runtime verification.

## Findings before this change

1. MSR `StorageNetwork.KindAt` recognized only Heart, Unit, and Connector.
2. MSR already defines `StorageAccessTile` and `CraftingAccessTile` as 2x2 tiles.
3. The original system treats Storage Access and Crafting Access as connected components.
4. The admin implementation explicitly includes both tile types in its network kind map.
5. Therefore, an Access or Crafting tile between two network sections could be treated as an empty cell by MSR's old scan, splitting the network.

## Changes made

- Added `Access` and `Crafting` network kinds.
- Added `StorageAccessTile` and `CraftingAccessTile` to tile classification.
- Added resolved top-left coordinate lists for Access and Crafting Unit nodes.
- Included `StorageComponentTile` as a traversable generic component node. Original `TEStorageComponent.AdjacentComponents` traverses every `StorageComponent`-derived tile, including the generic material component; it has no TileEntity and contributes no capacity.
- Kept inactive Storage Units out of the active inventory list.
- Sorted resolved owners by Y then X before collecting Units/Access/Crafting nodes, giving repeatable traversal and deposit order across scans.
- Kept the exactly-one-Heart validation and 6000-cell safety limit.

## Current behavior and limits

- Heart, Unit, Access, Crafting Unit, and generic Storage Component are collapsed to top-left owner coordinates through `TileObjectData.TopLeft`.
- Connector remains a passive 1x1 bridge and has no TileEntity.
- Access and Crafting Unit are discoverable network nodes, but this change does not add their TileEntities, UI interaction, or crafting station behavior.
- Storage Unit entities are included only if they resolve at their owner coordinate and are not inactive.
- The network result is still computed on demand; no persistent graph/cache or placement/removal invalidation system was added.
- The current implementation validates the presence of exactly one Heart before marking the result valid.

## Static validation checklist

- [x] All five core tile types plus the generic Storage Component node are recognized: Heart, Storage Unit, Connector, Storage Access, Crafting Unit, Component.
- [x] Generic Storage Component is traversed as a component node without a TileEntity or capacity.
- [x] Access/Crafting tiles are retained as traversable nodes.
- [x] Multi-tile owners are collapsed to top-left coordinates.
- [x] Inactive Storage Units are excluded from active unit results.
- [x] Unit ordering is deterministic by Y then X.
- [x] Exactly-one-Heart validation remains in place.
- [x] Scan limit remains enforced.
- [ ] Compile against installed BunnyLoader.
- [ ] Place all five tile types in-game and verify adjacency in all four directions.
- [ ] Verify connector chains and branches.
- [ ] Verify two Hearts invalidate the network.
- [ ] Verify a network survives world save/reload and entity reconstruction.
- [ ] Verify deposits distribute across all active tiers without loss or duplication.
- [ ] Verify inactive units retain contents but are not destinations.

## Verification status

Static source inspection and repository consistency checks only. No build, package, runtime, save/load, or device tests have been run. Do not describe this slice as playable or runtime-verified.


## Follow-up: inventory integrity and reconstruction safeguards

### Original source comparison

- Original `TEStorageHeart.GetStorageUnits()` obtains the connected unit entities from its component manager; `GetStoredItems()` aggregates non-air items from those units.
- Original `TEAbstractStorageUnit` persists both its inactive state and its assigned center coordinate. The inactive state is part of the unit's saved entity data.
- Original `TEStorageUnit.DepositToItemCollection` fills compatible existing stacks first, invokes stack hooks, then adds a cloned item only when a free slot exists. It updates the caller's remaining stack and does not report the item as accepted until it has actually been stored.
- Admin `NetworkAccess.Resolve` separately resolves the Heart, active units, Access/Crafting presence, and aggregate StorageGroup. Admin `Transfer.DepositSlot` removes from player inventory, attempts insertion, and returns any unaccepted remainder to the inventory. This is a useful transaction pattern, but its reduced type/prefix representation is not sufficient for MSR's full ItemIO persistence requirements.

### Additional changes made

- Added `StorageUnitEntity.SynchronizeTierFromTile()`. Network resolution calls it before using a unit, so a newly placed or reloaded advanced-style unit does not depend on waiting for its next Update tick before its capacity is correct.
- Network resolution now fails closed with `StorageUnitEntityMissing` if a placed Unit tile has no matching TileEntity. It no longer silently produces a partial network that could make inventory appear to be missing.
- Network resolution fails closed with `StorageUnitTileInvalid` if a resolved Unit entity cannot reconcile its actual tile style to a supported tier.
- Added active-network aggregate `UsedSlots` and `Capacity` values to `StorageNetworkResult`. Inactive units are excluded from both, while their saved contents remain owned by their own entity.
- Added `StorageHeartEntity.GetNetwork()`, `GetTotalCapacity()`, and `GetUsedSlots()`. These expose values only for a valid resolved network; invalid networks report zero capacity/usage and no active units.
- Heart deposit still transfers only the amount accepted by each unit and leaves any remainder on the source Item. No inventory copy was introduced at the Heart level.

### Additional static validation

- [x] Unit tier/style is synchronized from the tile before capacity aggregation.
- [x] Missing Unit TileEntity invalidates the network instead of silently omitting a storage node.
- [x] Unsupported Unit tile style invalidates the network.
- [x] Active-unit capacity and used-slot totals are aggregated.
- [x] Inactive units are excluded from active capacity and usage totals.
- [x] Heart inventory aggregation continues to read items from resolved active units only.
- [x] Heart deposit uses accepted counts and preserves unaccepted source remainder.
- [ ] Compare custom stack compatibility and hook behavior against the exact BunnyLoader runtime.
- [ ] Runtime test deposits across several units and tier branches.
- [ ] Runtime test inactive-unit contents remain intact while excluded from active capacity.
- [ ] Save world, reload, and verify the same item identities, prefixes, mod data, stack totals, tiers, and network membership.
- [ ] Test missing/corrupt entity recovery and ensure no item is silently lost.



## Placement integrity follow-up

- Original `StorageComponent.CanPlace` starts from the candidate's surrounding components and rejects placement when it would connect two Storage Centers. `TEStorageComponent.AdjacentComponents` uses eight perimeter offsets for 2x2 components and four cardinal offsets for 1x1 connectors, normalizing 2x2 cells by frame offsets.
- Added `StoragePlacement.CanPlace` and attached it to every MSR storage component tile, including the 1x1 Connector. The admin reference provides the BunnyLoader TileObjectData pattern but does not implement this original gameplay restriction.
- Static implementation mirrors original traversal and returns `-1` once a second Heart is found. It still requires build and in-game verification, especially around all four placement orientations and connector joins.
