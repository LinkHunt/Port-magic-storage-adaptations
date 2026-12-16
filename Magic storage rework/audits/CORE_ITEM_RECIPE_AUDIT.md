# MSR Core Item and Recipe Audit

Date: 2026-12-16
Branch: feature/msr-storage-foundation
Source of truth: selected original Magic Storage source under Magic storage source code/original/Items/.

## Confirmed placeable item scope

| Item | Original source | Tile target | Recipe |
|---|---|---|---|
| Storage Heart | Items/Components/StorageHeart.cs | Storage Heart | Storage Component + 2 Any Diamond + 3 Emerald, Work Bench |
| Storage Access | Items/Components/StorageAccess.cs | Storage Access | Storage Component + 1 Any Diamond + 3 Topaz, Work Bench |
| Crafting Access (MSR Crafting Unit) | Items/Components/CraftingAccess.cs | Crafting Access | Storage Component + 1 Any Diamond + 3 Sapphire, Work Bench |
| Storage Connector | Items/Components/StorageConnector.cs | Storage Connector | 16 Wood + 1 Iron/Lead Bar recipe group, Work Bench; output 16 |
| Storage Component | Items/Components/StorageComponent.cs | Storage Component | 10 Wood + 2 Iron/Lead Bars, Work Bench |
| Basic Storage Unit | Items/Components/Storage/StorageUnit.cs | Storage Unit | Storage Component + Any Chest + 10 Silver/Tungsten Bars, Work Bench |

The user-facing scope calls the crafting block Crafting Unit; the original class/item is named CraftingAccess. Portable crafting access variants are excluded.

## Storage Unit tier chain

Original source uses seven upgrade variants after Basic. Demonite and Crimtane are alternate first upgrades sharing the same 80-slot tier; subsequent capacities are 120, 160, 240, 320, and 640. The base unit recipe graph and tile framing are separate from the upgrade-item crafting recipes.

Confirmed upgrade-item recipes:

| Upgrade | Ingredients | Station |
|---|---|---|
| Demonite | 10 Demonite Bars + 1 Amethyst | Anvil |
| Crimtane | 10 Crimtane Bars + 1 Amethyst | Anvil |
| Hellstone | 10 Hellstone Bars + 1 Topaz | Anvil |
| Hallowed | 10 Hallowed Bars + Souls of Fright, Might, Sight + 1 Sapphire | Mythril Anvil |
| Blue Chlorophyte | 5 Shroomite Bars + 5 Spectre Bars + 2 Beetle Husks + 1 Emerald | Mythril Anvil |
| Luminite | 10 Lunar Bars + 5 each of Solar, Vortex, Nebula, Stardust Fragments + 1 Ruby | Ancient Manipulator |
| Terra | 1 Radiant Jewel + Any Diamond | Ancient Manipulator |

## First upgrade implementation slice (2026-12-16)\n\n- Added six upgrade item classes and recipes matching the original source: Demonite, Crimtane, Hellstone, Hallowed, Blue Chlorophyte, and Luminite.\n- Added the Terra upgrade item and original texture path, but its recipe remains intentionally unregistered until Radiant Jewel is ported. The original ingredient is not replaced with a guessed vanilla item.\n- Added a guarded in-memory tier transition method to StorageUnitEntity. It advances one tier only and does not rewrite or move stored items.\n- Upgrade item interaction/consumption, tier-specific multi-style tile framing, and the recipe that converts one Storage Unit item into another are not implemented yet.\n\n## Important implementation notes

- The original Any Diamond and Any Chest recipe groups need MSR-side registration. Do not silently replace them with a single vanilla item; that would change original recipe behavior.
- The original Any Silver Bar group includes Silver/Tungsten equivalence and must be preserved.
- Basic Storage Unit capacity and upgrade transitions must come from the original tier definitions, not be guessed from item class names.
- Storage Component is a crafting material and tile in the original mod. It is not one of the five requested functional components, but is required for original recipes.
- Original recipes use vanilla stations and recipe groups. BunnyLoader availability of every recipe-group registration hook still needs a source/API check before code is written.
- The six implemented upgrade recipes are source-matched. Terra's recipe is pending the Radiant Jewel item; unit-conversion recipes and in-world upgrade application remain pending.

## Verification status

Static original-source inspection only. No compilation, package build, in-game recipe visibility, placement, or save/load tests have been run.


## BunnyLoader recipe API and first implementation slice (2026-12-16)

The BunnyLoader Recipes/API Items documentation confirms these supported hooks and methods: ModSystem.AddRecipeGroups, RecipeGroup.Register(string, Func<string>, params int[]), ModItem.AddRecipes, ModItem.CreateRecipe, Recipe.AddIngredient, Recipe.AddRecipeGroup, Recipe.AddTile and Recipe.Register. The recipe-group setup runs before AddRecipes. The API docs also confirm ModItem.Texture can override the default namespace/class texture path.

The exact original group definitions were checked in MagicStorage Common/Systems/MagicRecipes.cs:

- AnyChest enumerates vanilla item samples whose createTile is marked TileID.Sets.BasicChest, with ItemID.Chest as its icon.
- AnyDiamond contains ItemID.Diamond and Magic Storage's ShadowDiamond.
- AnySilverBar contains ItemID.SilverBar and ItemID.TungstenBar.

MSR registers the same AnyChest predicate and AnySilverBar alternatives. AnyDiamond currently contains only the vanilla Diamond because ShadowDiamond is outside the selected five-component scope and is not being added as unrelated content. This is a deliberate compatibility difference, not an accidental omission.

### Code added

- Items/CorePlaceableItem.cs: shared original-style placeable item defaults.
- Items/CoreItems.cs: Storage Component, Storage Heart, Storage Access, Crafting Unit (original CraftingAccess), Storage Connector and Basic Storage Unit items, with original recipes and selected original PNG paths.
- Storage/CoreRecipeGroups.cs: AnyDiamond, AnyChest and AnySilverBar recipe groups.
- Tiles/BasicComponentTiles.cs: basic 2x2 Storage Component, Storage Access and Crafting Access tile shells with explicit item drops.
- Tiles/StorageTiles.cs: explicit original tile texture paths and item drops for Heart, Basic Storage Unit and Connector.

### Deliberate limits of this slice

- Storage Access and Crafting Access are placement shells only. Their network tile entities, right-click opening, inventory UI, station storage and touch handling are not implemented yet.
- Storage Component's original special placement rules and tile-entity behavior are not implemented yet.
- Only the Basic Storage Unit placeable item is wired. Advanced tier placeable variants and their original style mapping are deferred until the multi-style tile framing is ported; mapping all tiers to the current basic style would silently create incorrect capacity.
- The original ShadowDiamond alternate ingredient is not included, as described above.
- Asset paths are explicit and documented by BunnyLoader, but actual package loading still needs device verification.

## Validation status

Static code review only. No BunnyLoader compilation, package build, item registration test, recipe-menu test, placement/drop test, or in-game test has been run. The code should be treated as an implementation slice, not a playable release.


## Multi-style Storage Unit implementation (2026-12-16)

The original `CrossMod/Default/StorageUnitTiers.cs` and `Components/StorageUnit.cs` were checked directly. They define one shared Storage Unit tile with tier rows 0-7 and six state columns. The horizontal frame columns are empty, partially full, full, then the same three fullness states while inactive. Sprite rows are Basic 0, Demonite 1, Crimtane 2, Hellstone 3, Hallowed 4, Blue Chlorophyte 5, Luminite 6 and Terra 7. Capacity tier IDs are separate: Demonite and Crimtane both map to the 80-slot tier even though they have distinct sprite rows.

MSR now has:
- Tier-specific placeable item types using the matching original item textures and placement row. Entity initialization maps the tile's sprite row back to the correct capacity tier, including both Demonite and Crimtane variants.
- Shared tile object data configured with the original six horizontal styles.
- `StorageUnitFraming` to derive and apply all four 2x2 tile frames from variant sprite row, used slots and inactive state.
- Frame refresh after insert, withdraw and successful tier change.
- Single-player right-click upgrade application. An upgrade is consumed only after the entity accepts the exact next tier.
- Per-style item drops for each tier.
- Tier conversion recipes matching the original branch graph: Basic -> Demonite/Crimtane; either tier-1 branch -> Hellstone; then the linear late-game chain.

The item drop style mapping and actual TileObjectData placement behavior still require an in-game check. This is not compile-verified. Terra's conversion recipe references the Terra Upgrade item, whose own recipe is intentionally absent until Radiant Jewel exists in the selected MSR scope.
