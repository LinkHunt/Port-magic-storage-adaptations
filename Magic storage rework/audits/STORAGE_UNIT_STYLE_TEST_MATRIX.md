# Storage Unit Style and Upgrade Validation Matrix

Date: 2026-12-16
Branch: `feature/msr-storage-foundation`

## Capacity tier vs. sprite row

The original source uses separate capacity tiers and sprite rows. Demonite and Crimtane share the 80-slot capacity tier but have separate rows.

| Item variant | Sprite row | Capacity tier | Slots |
|---|---:|---:|---:|
| Basic | 0 | 0 | 40 |
| Demonite | 1 | 1 | 80 |
| Crimtane | 2 | 1 | 80 |
| Hellstone | 3 | 2 | 120 |
| Hallowed | 4 | 3 | 160 |
| Blue Chlorophyte | 5 | 4 | 240 |
| Luminite | 6 | 5 | 320 |
| Terra | 7 | 6 | 640 |

## Sprite state columns

| State | Frame X |
|---|---:|
| Empty, active | 0 |
| Partial, active | 36 |
| Full, active | 72 |
| Empty, inactive | 108 |
| Partial, inactive | 144 |
| Full, inactive | 180 |

Frame Y is `sprite row × 36`. Each object uses a 2×2 frame with 18-pixel offsets for the right and bottom cells.

## Allowed in-place upgrade transitions

| Current | Upgrade item | New variant | Expected capacity |
|---|---|---|---:|
| Basic | Demonite Upgrade | Demonite | 80 |
| Basic | Crimtane Upgrade | Crimtane | 80 |
| Demonite | Hellstone Upgrade | Hellstone | 120 |
| Crimtane | Hellstone Upgrade | Hellstone | 120 |
| Hellstone | Hallowed Upgrade | Hallowed | 160 |
| Hallowed | Blue Chlorophyte Upgrade | Blue Chlorophyte | 240 |
| Blue Chlorophyte | Luminite Upgrade | Luminite | 320 |
| Luminite | Terra Upgrade | Terra | 640 |

Any skipped tier, downgrade, wrong style for the target capacity tier, inactive unit, or max-tier upgrade must fail without consuming the held upgrade item.

## Required device tests

- [ ] Place each of the eight unit item variants and verify its sprite row and capacity.
- [ ] Deposit one stack and verify the partial-full frame.
- [ ] Fill the last available slot and verify the full frame.
- [ ] Toggle inactive state and verify the matching inactive frame.
- [ ] Upgrade each allowed path and verify the exact variant row, capacity, and one-item consumption.
- [ ] Attempt invalid upgrades and verify no item consumption or state mutation.
- [ ] Break each empty tier and verify the matching tier item drops.
- [ ] Verify non-empty units remain protected from mining/explosions.
- [ ] Save/reload each tier and verify tier, style, inactivity, contents, prefix, and mod data.
- [ ] Confirm no items are lost or duplicated across upgrade and reload.

## Verification boundary

The mapping and transition table are source-derived and statically reviewed. None of the device tests above are marked complete. Compilation and runtime behavior remain unverified.
