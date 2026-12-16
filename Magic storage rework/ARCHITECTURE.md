# Architecture

## Phase 1 implementation

- `Storage/StorageTier.cs`: built-in capacity table.
- `Storage/StorageUnitEntity.cs`: owns the authoritative list of complete Terraria Item instances and serializes each through ItemIO.
- `Components/StorageHeartEntity.cs`: coordinator; does not duplicate unit inventory.
- `Storage/StorageNetwork.cs`: four-neighbour scan and top-left owner normalization for 2x2 Heart/Unit and 1x1 Connector.
- `Tiles/StorageTiles.cs`: initial Heart, Unit, and Connector tile registrations.

## Invariants

1. Each stored item stack has exactly one owning StorageUnitEntity.
2. The Heart never keeps a second copy of unit contents.
3. Unit capacity is measured in occupied item slots, matching the original slot/tier model.
4. Unit save data uses ItemIO.Save/Load, preserving supported ModItem and GlobalItem data.
5. A network is usable only when exactly one Heart is discovered.
6. An inactive unit retains its data but is excluded from active network results.

## Deliberate first-pass limitation

Stack merging is not implemented yet. The first pass places an incoming stack in one free slot, preserving its full Item payload. Stack compatibility must be audited against BunnyLoader's actual Item/ItemLoader hooks before merging; comparing only type/prefix is unsafe for modded items with custom data.

## API evidence

- ItemIO.Save/Load and TagCompound list conversion: BunnyLoader source, verified in Phase 0.
- ModTileEntity SaveData/LoadData and IsTileValidForEntity: BunnyLoader source, verified in Phase 0.
- Generic_HookPostPlaceMyPlayer, TileObjectData, and TileEntity.TryGet: used by the selected admin BunnyLoader source.
- Runtime and compiler compatibility remain unverified.
