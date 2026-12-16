# Deposit Transaction Audit

Date: 2026-12-16  
Branch: `feature/msr-storage-foundation`  
Scope: single-player transfer from one source Item into all active Storage Units connected to a valid Storage Heart.

## Reference comparison

### Original Magic Storage

- `Magic storage source code/original/Components/TEStorageUnit.cs`, `DepositToItemCollection`:
  - Iterates existing entries first and merges compatible stacks before allocating a slot.
  - Calls the original stack hook before changing the destination stack count.
  - Propagates favorite and new-item flags.
  - Leaves any unaccepted remainder on the input Item.
  - If a slot is available, clones the remaining input Item into storage, preserving its item data.
- The original Heart obtains the connected Storage Units and distributes deposits through those unit inventories.
- The original `StorageAggregator` default compatibility rule was audited in the earlier stack-compatibility work: type/prefix, BunnyLoader stack hook, and strict normalized ItemIO identity. Custom aggregator extensions are not ported by this slice.

### Admin BunnyLoader reference

- `Magic storage source code/admin-reference/Common/Storage/Transfer.cs`:
  - `DepositSlot` checks blocked items and available room, takes from player inventory, inserts into the network, and returns any unaccepted remainder to inventory.
  - This is useful as a transfer-flow reference, but its compact `InvEntry` representation contains only type, prefix, stack, and favorite state. MSR must retain full Item instances and ItemIO data, so it does not adopt that reduced representation.
- Admin reference remains an implementation pattern only; original Magic Storage remains the gameplay authority.

## Current MSR implementation

- `StorageUnitEntity.Insert(Item source)`:
  1. Rejects null/air sources, inactive units, and full units.
  2. Visits existing stored entries first.
  3. Requires type/prefix match, `ItemLoader.CanStack`, and equal normalized full ItemIO identity.
  4. Calls `ItemLoader.OnStack` before increasing the destination stack.
  5. Propagates favorite/new-and-shiny flags.
  6. Clones the source into new slots while capacity remains.
  7. Returns the accepted item count and does not directly decrement the caller's stack.
- `StorageHeartEntity.Deposit(Item source)`:
  1. Resolves the valid network's active units in deterministic Y-then-X order.
  2. Passes the source through each unit until no remainder remains.
  3. Decrements the source stack by each unit's reported accepted count.
  4. Turns the source to air only when the full stack was accepted; otherwise leaves the remainder on the source.
  5. Returns the total accepted count.
- Inactive units are not destinations. Their saved contents are not moved or deleted by deposit.
- Invalid networks resolve to no storage destinations; the source Item remains unchanged.

## Static review findings

- Existing-stack merge precedes new-slot allocation inside each unit, including when the unit has reached its slot-count capacity. A full slot count prevents only new slot allocation; it must not prevent topping up partial stacks.
- Heart-level iteration allows one source stack to span multiple active Storage Units.
- New entries are cloned from the original Item, preserving prefix and serialized ModItem/GlobalItem data.
- Stack merging is conservative: if full ItemIO identity cannot be serialized, the items are not merged.
- The implementation deliberately does not remove an item from player inventory before storage has accepted it. This avoids the admin transfer's take-then-refund intermediate state.
- The Heart trusts the accepted count returned by each unit. Runtime tests must verify the returned count against actual inventory deltas.
- BunnyLoader's generated API reference documents `ItemLoader.StackItems(Item destination, Item source, out int numTransferred, bool infiniteSource, int numToTransfer)`; it must only be called after `CanStack` succeeds. MSR's compatibility predicate already performs that check.
- Per-unit exception atomicity is now implemented through staged inventory clones: existing entries are cloned, all compatibility/stack hooks/new-slot clones run against detached objects, and the live inventory list is replaced only after the full unit insertion succeeds. Any staging exception returns zero and leaves that unit's live inventory unchanged.
- The source passed to native `StackItems` is also a detached clone with `infiniteSource: true`; Heart-level source decrement happens only after a unit returns its committed accepted count.
- The frame refresh is isolated after commit because it is cosmetic; a framing exception cannot turn a committed deposit into an apparent failed transfer that the caller might retry.
- This protects MSR's inventory state from exceptions during a single unit insertion. It cannot roll back arbitrary external side effects performed by a third-party hook outside the Item instances, and multi-unit runtime behavior still needs exception-injection tests.
- Custom `StorageAggregator` compatibility extensions, blocked-item policy, deposit-all/quick-stack UI behavior, and favorite-slot rules are not implemented here.
- Withdrawal and crafting ingredient transactions are separate future slices.

## Required tests

- [x] Existing compatible stack fills before a new slot is allocated, even when the unit has no free slots.
- [ ] One input stack merges into existing stacks across multiple units.
- [ ] Remaining quantity creates new entries across multiple units.
- [ ] Full network leaves exact remainder in the source Item.
- [ ] Unit at slot capacity still accepts compatible items into partial existing stacks.
- [ ] Inactive units are skipped and retain their contents.
- [ ] Invalid/multiple-Heart network leaves source unchanged.
- [ ] Prefix and custom ItemIO data survive insertion and world save/load.
- [ ] Incompatible custom data never merges.
- [ ] ItemLoader.CanStack denial prevents merging.
- [ ] ItemLoader.OnStack is called with the exact accepted amount.
- [x] Source-level per-unit staging ensures hook/clone exceptions before commit leave the live unit inventory unchanged.
- [ ] Runtime exception-injection test confirms no loss or duplication across a multi-unit deposit.
- [ ] Repeated deposit attempts cannot duplicate an already accepted quantity.
- [ ] Large networks and many partially filled stacks remain performant.

## Verification status

This is a source-level audit only. No compile, package, in-game, save/load, exception-injection, or device test has been run. Per-unit exception atomicity is implemented in source, but end-to-end loss/duplication safety remains unverified until runtime tests.
