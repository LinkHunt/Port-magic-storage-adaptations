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
- Kept the ingredient `StorageComponentTile` outside the network: it is a crafting ingredient, not a connected component.
- Kept inactive Storage Units out of the active inventory list.
- Sorted resolved owners by Y then X before collecting Units/Access/Crafting nodes, giving repeatable traversal and deposit order across scans.
- Kept the exactly-one-Heart validation and 6000-cell safety limit.

## Current behavior and limits

- Heart, Unit, Access, and Crafting Unit are collapsed to top-left owner coordinates through `TileObjectData.TopLeft`.
- Connector remains a passive 1x1 bridge and has no TileEntity.
- Access and Crafting Unit are discoverable network nodes, but this change does not add their TileEntities, UI interaction, or crafting station behavior.
- Storage Unit entities are included only if they resolve at their owner coordinate and are not inactive.
- The network result is still computed on demand; no persistent graph/cache or placement/removal invalidation system was added.
- The current implementation validates the presence of exactly one Heart before marking the result valid.

## Static validation checklist

- [x] All five core tile types are recognized: Heart, Storage Unit, Connector, Storage Access, Crafting Unit.
- [x] Ingredient-only Storage Component is not treated as a network node.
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
