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

Original source uses seven upgrade tiers after Basic: Demonite, Crimtane, Hellstone, Hallowed, Blue Chlorophyte, Luminite, and Terra. Each tier item inherits the common storage-unit placeable behavior. The base class creates recipes that transform a unit into each tier listed by that tier's NextTiers; this is a tier graph, not necessarily one single linear chain. Original tier definitions must be consulted before implementing upgrade transitions.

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

## Important implementation notes

- The original Any Diamond and Any Chest recipe groups need MSR-side registration. Do not silently replace them with a single vanilla item; that would change original recipe behavior.
- The original Any Silver Bar group includes Silver/Tungsten equivalence and must be preserved.
- Basic Storage Unit capacity and upgrade transitions must come from the original tier definitions, not be guessed from item class names.
- Storage Component is a crafting material and tile in the original mod. It is not one of the five requested functional components, but is required for original recipes.
- Original recipes use vanilla stations and recipe groups. BunnyLoader availability of every recipe-group registration hook still needs a source/API check before code is written.
- No item classes or recipes were added by this audit. This document is a source mapping for the implementation phase.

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
- Only the Basic Storage Unit item is wired. Advanced tier item styles and upgrade application are deferred until the original multi-style tile framing is ported; mapping all tiers to the current basic style would silently create incorrect capacity.
- The original ShadowDiamond alternate ingredient is not included, as described above.
- Asset paths are explicit and documented by BunnyLoader, but actual package loading still needs device verification.

## Validation status

Static code review only. No BunnyLoader compilation, package build, item registration test, recipe-menu test, placement/drop test, or in-game test has been run. The code should be treated as an implementation slice, not a playable release.
