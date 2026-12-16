# Withdraw Transaction Audit

Date: 2026-12-16
Branch: `feature/msr-storage-foundation`

## Scope

This slice implements network-level extraction of one requested Item stack from active connected Storage Units. It does not yet insert directly into the player's inventory or implement Storage Access UI.

## Source comparison

### Original Magic Storage

- `TEStorageHeart.Withdraw` walks the connected Storage Units and requests matching items from each until the requested stack is satisfied.
- `TEStorageUnit.TryWithdraw` delegates to `WithdrawFromItemCollection`.
- The original collection routine searches backward through slots, matches item identity (including prefix by default), respects `keepOneIfFavorite`, and merges compatible withdrawn quantities while invoking stack hooks.
- Original Heart-level aggregation is the behavioral reference. MSR uses the conservative full ItemIO identity check already established for deposits, plus BunnyLoader's native `ItemLoader.StackItems` for aggregation.

### Admin BunnyLoader reference

- `Magic storage source code/admin-reference/Common/Storage/Transfer.cs` demonstrates a network extraction followed by inventory insertion and reinsertion of any amount that could not be placed.
- The admin model uses reduced type/prefix/stack entries. MSR does not adopt that representation because its save requirement includes complete ItemIO data and modded item state.
- Direct player-inventory insertion is deliberately deferred until the exact BunnyLoader inventory slot conventions and safe rollback path are verified.

## Current implementation

- `StorageHeartEntity.Withdraw(Item lookFor, int amount, bool keepOneIfFavorite)` rejects invalid requests and invalid networks.
- It caps one returned stack to the requested item's `maxStack`.
- It visits active units in the network's deterministic Y-then-X order.
- It clones each visited unit inventory before editing it.
- Matching requires type, prefix, BunnyLoader `ItemLoader.CanStack`, and normalized full `ItemIO.Save` identity.
- Favorite protection retains one item in a favorited stored stack when requested.
- Extracted quantities are combined through `ItemLoader.StackItems` with `infiniteSource: true`; staged source quantities are reduced using the returned transfer count.
- All affected unit snapshots are committed only after staging and stack hooks finish. A pre-commit exception leaves live unit inventories unchanged.
- The returned Item is a detached complete clone. The caller owns delivery after the method returns.

## Transaction boundary and limitations

- This method returns an Item; it does not write to `Player.inventory`. Therefore it cannot silently consume storage when an inventory is full, but callers must not discard the returned Item.
- The player-inventory insertion transaction is a separate required slice. It must stage destination slots or establish a complete rollback before any storage commit.
- As with deposit, arbitrary third-party hook side effects outside the staged Item objects cannot be rolled back.
- The current API returns at most one stack per call. Requests above `maxStack` are capped; multi-stack bulk withdrawal is not implemented.
- This is source-level implementation only. No compile, in-game, save/load, exception-injection, or device test has been run.

## Required tests

- [ ] Withdraw from one unit, partial stack.
- [ ] Withdraw across multiple units with same exact ItemIO identity.
- [ ] Same type with different prefix remains separate.
- [ ] Same type/prefix with different ModItem or GlobalItem data remains separate.
- [ ] `keepOneIfFavorite` retains exactly one item in favorited stacks.
- [ ] Requested amount smaller than available.
- [ ] Empty network, invalid network, inactive units, and missing entities.
- [ ] Full unit inventory and removal of last item.
- [ ] Stack hook accepts partial quantity, declines, or throws.
- [ ] Clone/serialization exception before commit leaves every live unit unchanged.
- [ ] Player inventory full: delivery integration must not commit extraction until destination capacity is secured.
- [ ] Save/load after extraction has no loss or duplication.
