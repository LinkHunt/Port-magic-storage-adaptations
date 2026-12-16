# Implementation Status

Last updated: 2026-12-16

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
- [x] Four-neighbour network scan across Heart, Unit, and Connector tiles.
- [x] Network validation requires exactly one Heart.
- [x] Non-empty Storage Units cannot be broken through any clicked cell of the 2x2 tile (top-left entity coordinate normalization).

### Known incomplete work
- [ ] Build/compile against the exact BunnyLoader version.
- [ ] Runtime placement and TileEntity lifecycle.
- [ ] Save/load round-trip on device.
- [x] Conservative stack merge: vanilla `Item.CanStack`, BunnyLoader `ItemLoader.CanStack`, and normalized full `ItemIO` identity must all agree; `ItemLoader.OnStack` runs before the stack count changes. Merging is disabled when identity serialization throws.
- [x] Storage upgrade item definitions and guarded in-memory tier transition method.
- [ ] Connect upgrade items to Storage Unit right-click interaction and update tile framing/style for each tier.
- [ ] Heart destruction/drop behavior.
- [ ] Connector and multi-tile adjacency behavior in-game.
- [ ] Item recovery/quarantine for malformed save entries.
- [ ] UI, deposit/withdraw interface, crafting, and mobile touch tests.

## Evidence labels
- SOURCE VERIFIED: API/pattern found in BunnyLoader source or selected reference.
- COMPILE VERIFIED: built against the exact target toolchain.
- RUNTIME TESTED: exercised in BunnyLoader in-game.
- SAVE/LOAD VERIFIED: world restart round-trip confirmed without loss or duplication.

No implementation in this branch is currently marked COMPILE VERIFIED or RUNTIME TESTED.


## Phase 1 - Tier upgrade slice (2026-12-16)

- Added six upgrade item definitions with original recipes: Demonite, Crimtane, Hellstone, Hallowed, Blue Chlorophyte and Luminite.
- Added the Terra upgrade item texture/type, but its recipe is intentionally blocked until the original Radiant Jewel material is ported. No substitute ingredient was invented.
- Added `StorageUnitEntity.TryUpgradeTo`: advances exactly one capacity tier and preserves the stored item collection.
- Demonite and Crimtane both target tier 1 (80 slots), matching the original branching progression.
- This slice is source-only. Upgrade items are not yet consumed by tile interaction, and tier-specific multi-style tile framing is not wired. No build or runtime verification.
