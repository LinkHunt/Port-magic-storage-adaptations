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
- [x] Empty Storage Units cannot be broken through the tile's CanKillTile guard.

### Known incomplete work
- [ ] Build/compile against the exact BunnyLoader version.
- [ ] Runtime placement and TileEntity lifecycle.
- [ ] Save/load round-trip on device.
- [ ] Stack compatibility and merging hooks. Current first pass stores each incoming stack in a free slot and intentionally does not merge.
- [ ] Upgrade item implementation and tier transition interaction.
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
