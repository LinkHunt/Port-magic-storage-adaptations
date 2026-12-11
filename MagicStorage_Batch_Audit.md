# Magic Storage 2025.7 Batch Audit (BunnyLoader)

Tanggal audit: 2026-12-11 (sesi lokal, read-only audit). Sumber yang dibaca: source asli Magic Storage, BunnyLoader API dump (`/storage/emulated/0/Download/BunnyLoader-API/`), BunnyLoader C# source mirror (`/data/local/tmp/opencode/bl-csharp-src/`), dan source SerousCommonLib lokal (`/data/local/tmp/opencode/ms/SerousCommonLib/`). Tidak ada compile/build yang dijalankan; temuan compile adalah klasifikasi audit.

## Ringkasan eksekutif

- Inventori (kecuali `_External/`): **491 file C#, 56.740 baris**. Total termasuk `_External/System/Runtime/CompilerServices/IgnoresAccessChecksToAttribute.cs`: 492 file, 56.749 baris. `_External` adalah shim runtime/compiler (1 file, 9 baris), bukan subsistem tML.
- Subsystem terbesar: `Common` 143 file/14.295 baris (Auditing 44, RecurrentRecipes 16, Shimmering 13, Threading 8, IO 11, Systems 18 lain), `UI` 75/13.572, `CrossMod` 91/4.182, `Items` 65/2.778, `Components` 22/5.690, root 21/9.304, `Sorting` 22/1.926, `Edits` 15/1.783.
- 10 file yang disebut sudah diaudit sebelumnya tidak diaudit ulang secara detail: `Components/StorageComponent.cs`, `Components/StorageConnector.cs`, `Components/TEStorageComponent.cs`, `Components/TEStorageCenter.cs`, `Components/TEStorageHeart.cs`, `Components/TEAbstractStorageUnit.cs`, `Components/TEStorageUnit.cs`, `CrossMod/Storage/StorageUnitTier.cs`, `CrossMod/Storage/StorageUnitTierLoader.cs`, `CrossMod/Storage/StorageTierModifierLoader.cs` (+ `StorageTierModifier.cs` terkait). Di disk hanya ditemukan 3 report audit lama: `Magic storage adaptation/Audit/CrossMod-Storage-StorageUnitTierLoader.md`, `CrossMod-Storage-StorageTierModifierLoader.md`, `StorageTierModifier_Audit.md`. Diskrepansi ini dicatat; audit lama yang lain tidak diasumsikan ada/tidak ada.
- Porting **tidak** bisa langsung compile. Blocker utama: dependency **SerousCommonLib** (UI/input/config/edit helper), **Edits IL/MonoMod** (15 file), `ModContent.GetContent<T>` (tidak ada; interface `IValidateAtPostSetupContent` justru milik project), `RecipeGroup` API shape berbeda (BL struct/proxy, bukan collection tML), `ItemIO.SendModData`/API ItemIO terbatas, `UIToggleImage`/`UIAutoScaleTextTextPanel` hilang, `PlayerInput` tidak ditemukan di API dump/source mirror BL, `BuildInfo.tMLVersion` + `Mod.TModLoaderVersion`, `RecipeLoader` callback/consume/decraft API tidak publik, `LoaderUtils`/`EntityGlobalsEnumerator`/`ItemLoader.HookNetReceive` tidak ada, `Unloaded*` tidak ada, dan `TagCompound`/`ModPacket`/`BitsByte`/packet format perlu adaptasi manual. `Main.ActivePlayers` justru ada di source mirror BL; `Utils.Hex3` dan `Point16.X/Y` juga tersedia, jadi bukan blocker.
- Ada bukti port lama di `/data/local/tmp/opencode/ms/proj/` dan audit API lama `/data/local/tmp/opencode/ms/audit/API-AUDIT.md`. Itu dipakai sebagai bukti kompatibilitas, bukan status implementasi saat ini.

## Metode dan batas audit

- Audit dilakukan langsung pada source tree asli di `Source - 2025.7/` (bukan dari nama class atau dari `/data/local/tmp/opencode/ms/src/`).
- Verifikasi API memakai dua sumber: API dump `/storage/emulated/0/Download/BunnyLoader-API/` dan source mirror BunnyLoader `/data/local/tmp/opencode/bl-csharp-src/`. API dump tidak lengkap; kalau sebuah simbol tidak ada di dump tetapi ada di source mirror, source mirror yang dipakai. Kalau tidak ada di dua-duanya, statusnya "belum ditemukan", bukan otomatis "tidak ada di runtime".
- Tidak ada build/compile yang dijalankan. Istilah **BLOCKER** berarti source saat ini pasti tidak bisa dikompilasi/dijalankan tanpa perubahan arsitektur berdasarkan simbol yang tidak tersedia, bukan hasil error compiler.
- File yang sudah diaudit sebelumnya tidak diulang detailnya. Audit ini fokus pada subsistem lain dan pada dependency yang memengaruhi file yang sudah diaudit.

Asumsi dan ketidakpastian yang dipakai:

- API dump dan source mirror BL bisa berbeda versi. Kalau keduanya tidak memuat simbol, statusnya **belum ditemukan**, bukan bukti absolut bahwa runtime tidak punya simbol itu.
- Source `SerousCommonLib` lokal dianggap mewakili dependency yang dipakai, tetapi versinya belum dicocokkan dengan versi build Magic Storage.
- Nomor baris mengacu ke tree decompile `Source - 2025.7/`; format ulang source bisa menggeser nomor.
- Tidak ada compile, jadi daftar blocker adalah hasil pembacaan simbol, bukan daftar error compiler lengkap.

## Inventaris file dan subsistem

Total source `.cs` di tree asli: **491 file, 56.740 baris** (tanpa `_External`). Dengan shim `_External/System/Runtime/CompilerServices/IgnoresAccessChecksToAttribute.cs`: **492 file, 56.749 baris**. Shim `_External` hanya 9 baris dan bukan subsistem mod.

| Area | File | Baris | Isi utama |
|---|---:|---:|---|
| root | 21 | 9.304 | `MagicStorageMod`, `NetHelper`, `CraftingGUI`, `StorageGUI`, `DecraftingGUI`, `EnvironmentGUI`, `Utility`, `InterfaceHelper`, `MessageType` |
| `Common` total | 143 | 14.295 | sistem inti, IO, player, command, drop rule, threading, auditing, resep rekursif, shimmer |
| `Common/Systems` | 18 | - | `MagicCache`, `MagicRecipes`, `MagicUI`, `Netcode`, `SecuritySystem`, `StorageWorld`, `LateTypeValidator` |
| `Common/Systems/Auditing` | 44 | - | audit file, entry, table, packet interceptor, security network |
| `Common/Systems/RecurrentRecipes` | 16 | - | simulasi craft rekursif, node/tree, condition |
| `Common/Systems/Shimmering` | 13 | - | decraft/shimmer result, report, NPC spawn, metrics |
| `Common/Threading` | 8 | - | work manager/thread pool, pure .NET |
| `Common/IO` | 11 | - | kompresi, bit buffer, tracker, net compression |
| `Components` | 22 | 5.690 | tile entity storage, heart, center, unit, access, connector, crafting access |
| `CrossMod` total | 91 | 4.182 | API publik, tier storage, opsi sorting/filtering, call function, aggregator |
| `CrossMod/Storage` | 5 | - | `StorageUnitTier`, loader, modifier, fullness; sudah diaudit detail |
| `CrossMod/Default` | 11 | - | tier bawaan (`TierBasic` sampai `TierTiny`) |
| `CrossMod/Calls/Functions` | 17 | - | fungsi `Mod.Call` untuk mod lain |
| `Items` | 65 | 2.778 | base item, storage core/unit/upgrade, access, security, error/config/shimmer display |
| `Stations` | 17 | 718 | station gabungan, altar; sebagian besar `ModItem`/`ModTile` biasa |
| `Sorting` | 22 | 1.926 | comparator, filter, tooltip search, parallel enumerable |
| `UI` total | 75 | 13.572 | element, state, history, input, security, selling, shimmer |
| `UI/States` | 9 | - | `StorageUIState`, `CraftingUIState`, `DecraftingUIState`, `SecurityUIState`, `EnvironmentUIState` |
| `UI/History` | 8 | - | history collection/entry resep dan shimmer |
| `UI/Input` | 7 | - | search bar, password/name input, network input |
| `UI/Security` | 7 | - | popup password, network info, report |
| `UI/Selling` | 5 | - | sell popup, duplicate finder |
| `Edits` | 15 | 1.783 | detour `On_*` dan IL/MonoMod hook |
| `Players` | 2 | 741 | `StoragePlayer`, `MagicKeys` |
| `NPCs` | 2 | 629 | `Golem`, `GolemProfile` |
| `_Global` | 2 | 358 | generated readonly list/array helper |
| `Modules` | 4 | 255 | inventory/infinite item module |
| `Configs` | 2 | 204 | client/server config |
| `TagHandlers` | 1 | 165 | `RecipeGroupTagHandler` |
| `Examples` | 6 | 125 | contoh tier/core/unit/upgrade; modifier contoh inert |
| `Properties` | 1 | 15 | assembly metadata |

Inventori mesin lengkap (path, jumlah baris, namespace, deklarasi tipe, attribute) ada di `/data/local/tmp/opencode/ms_inventory.json`. File itu bukti inventaris, bukan bagian source mod.

### File yang sudah diaudit sebelumnya dan tidak diulang

`Components/StorageComponent.cs`, `Components/StorageConnector.cs`, `Components/TEStorageComponent.cs`, `Components/TEStorageCenter.cs`, `Components/TEStorageHeart.cs`, `Components/TEAbstractStorageUnit.cs`, `Components/TEStorageUnit.cs`, `CrossMod/Storage/StorageUnitTier.cs`, `CrossMod/Storage/StorageUnitTierLoader.cs`, `CrossMod/Storage/StorageTierModifierLoader.cs`, dan `CrossMod/Storage/StorageTierModifier.cs` terkait.

Di disk hanya ditemukan tiga report lama:

- `/storage/emulated/0/Download/Magic storage adaptation/Audit/CrossMod-Storage-StorageUnitTierLoader.md`
- `/storage/emulated/0/Download/Magic storage adaptation/Audit/CrossMod-Storage-StorageTierModifierLoader.md`
- `/storage/emulated/0/Download/Magic storage adaptation/Audit/StorageTierModifier_Audit.md`

Tujuh report lain yang disebut sudah ada tidak ditemukan. Audit ini tidak menyimpulkan report itu tidak pernah dibuat; kemungkinan path/nama berbeda atau tidak tersimpan. Isi detail tujuh file itu tetap dianggap sudah diketahui dari sesi sebelumnya, bukan diverifikasi ulang di sini.

## Peta dependency

Alur dependency utama:

```text
MagicStorageMod
  -> SerousCommonLib.API.Helpers.LocalizationHelper
  -> CheckModBuildVersionBeforeJIT -> BuildInfo.tMLVersion + Mod.TModLoaderVersion
  -> InterfaceHelper -> UI/Serous
  -> StorageUnitTierLoader -> StorageUnitTier
  -> StorageTierModifierLoader -> ModContent.GetContent<StorageUnitTier>()
  -> SortingOptionLoader / FilteringOptionLoader
  -> NetHelper -> ModPacket, TagCompound, BitsByte, ItemIO
  -> Common.MagicCache
       -> Main.recipe (GameArray<Recipe>)
       -> RecipeGroup.recipeGroups / ValidItems
       -> ContentSamples.ItemsByType
       -> RecipeLoader.*
       -> RecurrentRecipes + Shimmering + Sorting
  -> Components (TEStorage*) -> StorageUnitTier, NetHelper, SecuritySystem
  -> UI/States -> SerousCommonLib.UI + MagicUI -> PlayerInput/Main input
  -> Edits -> SerousCommonLib.API.Edit + MonoMod.Cil/ILHook
  -> TagHandlers -> ChatManager/ITagHandler/TextSnippet (proxy structs)
```

Dependency eksternal yang tidak ada di tree asli:

| Dependency | Bukti | Dampak |
|---|---|---|
| `SerousCommonLib` | 31 file memakai `using SerousCommonLib.UI`; 19 file `SerousCommonLib.API`; 3 file `.API.Helpers`; 3 file `.API.Input`; 1 file `.API.Iterators` | UI, input, config option, edit wrapper, sorting iterator |
| MonoMod / Mono.Cecil | `Edits/*` memakai `MonoMod.Cil`, `MonoMod.RuntimeDetour`, `ILContext`, `ILHook` | 11 dari 15 file `Edits` tidak bisa dipindah apa adanya |
| BuildInfo tML | `CheckModBuildVersionBeforeJIT.cs:28` | version gate tidak bisa dipertahankan tanpa nilai versi pengganti |
| `Unloaded*` tML | `UnloadedPrefix`, `UnloadedGlobalItem`, `UnloadedItem` dipakai di `CrossMod/StorageAggregatorLoader.cs:147-149,206`, `Components/TEStorageHeart.cs:956`, `Common/Global/GUITooltips.cs` | fitur "unloaded item" tidak punya tipe padanan di BL |
| `Fargowiltas` | `Stations/*` memakai `Fargowiltas.Find<ModItem>` | soft dependency; harus null-safe |

`SerousCommonLib` lokal tersedia di `/data/local/tmp/opencode/ms/SerousCommonLib/`, jadi ini bukan dependency gelap. Tetapi source itu memakai `Terraria.GameInput.PlayerInput`, `Terraria.ModLoader.UI`, dan beberapa internal UI; jadi memindahkannya tetap pekerjaan adaptasi, bukan copy folder.

## Matriks kompatibilitas tML ke BunnyLoader

Status per subsistem:

| Subsistem | Status | Alasan dan bukti |
|---|---|---|
| Bootstrap/root (`MagicStorageMod`, `CheckModBuildVersionBeforeJIT`) | **ADAPT/BLOCKER** | `MagicStorageMod.cs:32` memakai `PreJITFilter` (ada), tetapi `CheckModBuildVersionBeforeJIT.cs:27-28` memakai `Mod.TModLoaderVersion` dan `BuildInfo.tMLVersion` yang tidak ditemukan di API/source mirror BL. `Unload` di `MagicStorageMod.cs:45-58` juga tidak bisa diandalkan kalau loader tidak memanggil `Unload`. |
| Components storage (sudah diaudit) | **ADAPT** | Tipe `ModTileEntity`, `TileEntity`, `Point16`, `TagCompound` ada. Risiko: `UnloadedGlobalItem` (`TEStorageHeart.cs:956`), format `ModPacket`, `Item` handle struct, dan `StorageAccess` memakai `PlayerInput` (`Components/StorageAccess.cs:157-159`). |
| CrossMod storage/tier (sudah diaudit) | **ADAPT** | Graf tier dan modifier sebagian besar logika murni. `StorageTierModifierLoader.cs:42` memakai `ModContent.GetContent<StorageUnitTier>()` yang tidak ada; ganti dengan enumerasi `Mod.GetContent<T>()`. Mutasi graf hanya saat `Loading == true`, dan modifier berjalan setelah `Loading = false` (`MagicStorageMod.cs:75-76`, `StorageUnitTierLoader.cs:57-59`). |
| CrossMod option/call/aggregator | **ADAPT** | `ModType`, `ModSystem`, `ILoadable`, `LocalizedText`, `Mod.Call` umumnya ada. `StorageAggregatorLoader` memakai `UnloadedPrefix`/`UnloadedGlobalItem` dan `item.Globals`; `StorageAggregator.cs:27,43` memakai `LoaderUtils.HasOverride`; `ModContent.GetContent` juga muncul di loader tier. |
| Items (`Items/*`) | **ADAPT** | `ModItem`, `Recipe`, `Item`, `ResearchUnlockCount`, `ItemGroup` ada. Base item memakai interface lokal `IValidateAtPostSetupContent` (aman) tetapi validasinya dijalankan lewat `ModContent.GetContent` (`LateTypeValidator.cs:11`). `BaseStorageCore`/`UnitItem` memakai `ContentSamples.ItemsByType.TryGetValue` (didukung). |
| Stations | **DIRECT/ADAPT** | `ModItem`, `ModTile`, `TileObjectData`, `ModTile.AdjTiles`, `CreateMapEntryName` tersedia. Perlu cek `Item.ResearchUnlockCount`/`ModifyResearchSorting` dan soft dependency Fargowiltas. Tidak ada blocker struktural besar. |
| Sorting | **BLOCKER/ADAPT** | `ItemSorter.cs:401` memanggil `Main.MouseText_DrawItemTooltip_GetLinesInfo` dengan signature lama (source 10 argumen; API BL 12 argumen), dan `:495` memakai `ItemLoader.ModifyTooltips` statis yang tidak ada di API (yang ada hanya `GlobalItem.ModifyTooltips`/`ModItem.ModifyTooltips`). `ItemFilter.cs:101,105` memakai `RecipeGroup.ValidItems.Contains`, sedangkan `ValidItems` di BL berupa `GameObject`. |
| Common/Systems (`MagicCache`, `MagicRecipes`, `Netcode`, `SecuritySystem`, `StorageWorld`, `LateTypeValidator`) | **BLOCKER/ADAPT** | `MagicCache.cs:45` memakai `RecipeGroup.recipeGroups[id]` dan `:217` memakai `ValidItems`; `:243` memakai `ContentSamples.ItemsByType.Keys` yang tidak ada di `ItemSamples`; `:250` memakai `Condition.NearShimmer` yang tidak ada (padanan `Condition.InAether`). `Main.recipe` sendiri adalah `GameArray<Recipe>` yang mengimplementasikan `IEnumerable<T>` di source mirror, jadi `.Take` bukan blocker. `LateTypeValidator.cs:11,19` memakai `ModContent.GetContent` dan `LoaderUtils.ForEachAndAggregateExceptions`; `StorageAggregator.cs:27,43` memakai `LoaderUtils.HasOverride`. |
| RecurrentRecipes | **ADAPT** | Algoritma graph/node tidak memakai UI. `AvailableRecipeObjects.cs:55` memakai `RecipeLoader.RecipeAvailable` (ada); `:106` memakai `RecipeGroup.recipeGroups`/group lookup. Butuh adapter group dan konsistensi condition. |
| Shimmering | **ADAPT** | `ShimmerMetrics.cs:150` memakai `RecipeLoader.DecraftAvailable` dan `:177` `RecipeLoader.ConsumeIngredient`, dua-duanya tidak publik di BL. `:169` mengasumsikan `recipe.customShimmerResults` adalah `List<Item>`, sedangkan API BL mengekspos `GameObject`. `Condition.InAether` bisa menggantikan `NearShimmer`. |
| Auditing | **ADAPT/DEFER** | Sebagian besar C# murni dan serialisasi. `AuditItemTable.cs:33` memakai `ModContent.GetContent<ModItem>()`; `AuditSystem.cs:64,1363` dan `PacketIntersceptor.cs:33` meng-cast `Main.ActiveWorldFileData` ke `FileData`; BL punya `WorldFileData` dan `FileData` sebagai proxy terpisah. Cocok ditunda setelah storage/netcode stabil. |
| Threading | **DIRECT** | 8 file hanya memakai `System.Threading`, `Task`, `Interlocked`, `CancellationToken`; tidak ada tML. Aman dipindah lebih dulu. |
| Common/IO | **ADAPT** | Buffer/kompresi sebagian murni. `NetCompression.cs:67` memakai `ItemIO.SendModData` dan `:125` `ReceiveModData`; BL `ItemIO` hanya `Save`/`Load`/`Send`/`Receive` biasa. Perlu adapter format. |
| Players (`StoragePlayer`, `MagicKeys`) | **ADAPT** | `Player` adalah handle struct, bukan class. `storagePlayer` menyimpan `Item[]`, `Point16`, `TagCompound`, dan state UI; null/ownership semantics harus diubah. `StoragePlayer.cs:241-263` memakai `BitsByte` constructor/operator yang tidak ada di proxy BL. |
| Commands | **DIRECT/ADAPT** | `ModCommand` ada. Command operator/security memakai `Player` dan network; perlu cek permission dan `Main.player`. |
| DropRules | **ADAPT/DEFER** | `PityDropsHandler` sebagian logika murni; efek Bestiary-nya bergantung pada `PityDropsDynamicPercentageILEdit` (IL/reflection). Fitur pity di UI Bestiary harus ditunda. |
| NPCs | **DIRECT/ADAPT** | `GlobalNPC`, `ModNPC`/`NPC` ada. Tidak ada dependency UI. Perlu cek signature hook yang dipakai. |
| Modules | **ADAPT** | Inventory/Journey module memakai `Player`, `Item`, config; belum ada bukti blocker struktural. |
| Configs | **DIRECT** | `ModConfig`, `ConfigScope`, `LocalizedText` tersedia. Perlu penyesuaian jika memakai `Color.Hex3`; yang dipakai source adalah `Utils.Hex3`, bukan blocker. |
| `Common/Global` | **ADAPT** | `GUITooltips.cs:55` dan `StorageAggregatorLoader.cs:202` memakai `item.Globals`; BL hanya `EntityGlobals`. `GUITooltips.cs:55` dan `Utility.cs:645` juga memakai `EntityGlobalsEnumerator<GlobalItem>`/`ItemLoader.HookNetReceive` yang tidak ditemukan. |
| UI core/states (75 file) | **BLOCKER** | `SerousCommonLib.UI` dipakai 31 file: `TextInputBar` 87 hit/17 file, `EnhancedItemSlotV2` 75/10, `BaseClippedList` 28/7, `NewUISlotZone` 27/7, `NewUIList` 13/7, `UIDragablePanel` 12/3, `UISearchBar` 7/2. `UIToggleImage` 36/7 dan `UIAutoScaleTextTextPanel` 2/1 tidak ada di BL. `UILoadingProgress.cs:5,14,39` memakai `Terraria.ModLoader.UI` yang hanya punya `UICommon`. |
| Edits | **BLOCKER/ADAPT** | 11 file memakai IL/MonoMod; hanya 4 detour yang punya padanan `On_*` (lihat bawah). `SerousCommonLib.API.Edit` sendiri wrapper `ILoadable`, tetapi `ILHelper` memakai `Mono.Cecil.Cil`, `MonoMod.Cil`, dan reflection. |
| TagHandlers | **BLOCKER** | `RecipeGroupTagHandler.cs:16` mengimplementasikan `ITagHandler` dan `:18` menurunkan `TextSnippet`; di BL keduanya proxy `struct`. `ChatManager.Register` juga tidak ada, `_handlers` hanya `GameObject` (`:96,101`). |
| Examples | **ADAPT** | `ExampleStorageTierModifier.cs:6` adalah `[Autoload(false)]`, jadi inert. Contoh lain bergantung pada base tier/core/unit yang harus selesai dulu. |
| `_Global`, `Properties`, `_External` | **DIRECT** | Helper generated dan assembly metadata; `_External` shim hanya untuk akses internal. Tidak perlu diporting sebagai fitur. |

## Compile blocker yang terverifikasi

### 1. `SerousCommonLib` tidak ada di source mod

Bukti: `using SerousCommonLib.UI` 31 file, `using SerousCommonLib.API` 19 file, `using SerousCommonLib.API.Helpers` 3 file, `using SerousCommonLib.API.Input` 3 file, `using SerousCommonLib.API.Iterators` 1 file. Class yang langsung dipakai antara lain:

- `TextInputBar` — 87 hit/17 file, termasuk `StorageGUI.cs:851`, `DecraftingGUI.cs:256`, `CraftingGUI.cs:1941`, `UI/Security/PasswordRequestPopup.cs:51`.
- `EnhancedItemSlotV2` — 75 hit/10 file, termasuk `UI/NewUISlotZone.cs:105`, `UI/MagicStorageItemSlot.cs:11`.
- `BaseClippedList` — 28 hit/7 file, termasuk `UI/UIDropdownMenu.cs:172`, `UI/History/HistoryCollection.cs:46`.
- `NewUISlotZone` — 27 hit/7 file, termasuk `UI/NewUISlotZone.cs:13`, `UI/States/DecraftingUIState.cs:190`.
- `NewUIList` — 13 hit/7 file, termasuk `UI/UIDropdownMenu.cs:74`, `UI/States/SecurityUIState.cs:103`.
- `UIDragablePanel` — 12 hit/3 file, termasuk `UI/RecipeHistoryPanel.cs:17`, `UI/States/BaseStorageUI.cs:45`.
- `UISearchBar` — `UI/UISearchBar.cs:20`, `Common/Systems/MagicUI.cs:470,636`.
- `ModLoadingProgressHelper` — 16 hit di `Common/Systems/MagicCache.cs` dan `Common/Systems/MagicRecipes.cs` (contoh `MagicCache.cs:183`).
- `LocalizationHelper` — `MagicStorageMod.cs:39`, `MagicRecipes.cs`, `MagicCache.cs`.

`CrossMod/Control/UIOptionConfigurationManager` bukan dependency Serous; file itu milik project sendiri (`CrossMod/Control/UIOptionConfigurationManager.cs:13`).

Kesimpulan: seluruh `UI` dan beberapa root GUI tidak akan compile sebelum shim/port Serous disiapkan. Ini bukan blocker yang tidak bisa diselesaikan karena source Serous tersedia, tetapi volumenya besar dan menyentuh input/internal UI.

### 2. `ModContent.GetContent<T>` dan `LoaderUtils` tidak tersedia

Source memakai:

- `ModContent.GetContent<T>` — `CrossMod/Storage/StorageTierModifierLoader.cs:42`, `Common/Systems/LateTypeValidator.cs:11,19`, `Common/Systems/Auditing/AuditItemTable.cs:33`.
- `LoaderUtils.ForEachAndAggregateExceptions<T>` — `Common/Systems/LateTypeValidator.cs:11,19`.
- `LoaderUtils.HasOverride<T>` — `CrossMod/StorageAggregator.cs:27,43`.

Di BL, `Mod` punya `GetContent<T>()` (source mirror `Terraria/ModLoader/Mod.cs`), tetapi `ModContent.GetContent<T>()` statis dan class `Terraria.ModLoader.Core.LoaderUtils` tidak ditemukan. Adapter yang disarankan: kumpulkan dari `ModLoader.Mods` -> `mod.GetContent<T>()`, atau daftarkan validator lewat loadable sendiri. `ForEachAndAggregateExceptions` bisa diganti loop `try/catch` + agregasi exception. `HasOverride` bisa diganti deteksi `GetType().GetMethod(...).DeclaringType != typeof(StorageAggregator)` atau selalu panggil callback dengan pengaman. Interface `IValidateAtPostSetupContent` dan `IValidateAtPostSetupRecipes` sendiri **ada di project** (`Common/Systems/IValidateAtPostSetupContent.cs`, `...Recipes.cs`), jadi yang hilang hanya API agregasinya, bukan interface-nya.

### 3. Bentuk `RecipeGroup` berbeda

Source mengasumsikan koleksi/dictionary tML:

- `RecipeGroup.recipeGroups[id]` — `Common/Systems/MagicCache.cs:45`, `Common/Systems/RecurrentRecipes/AvailableRecipeObjects.cs:106`, `TagHandlers/RecipeGroupTagHandler.cs:114`.
- `RecipeGroup.recipeGroupIDs` — `TagHandlers/RecipeGroupTagHandler.cs:114`.
- `RecipeGroup.ValidItems` sebagai koleksi — `Common/Systems/MagicCache.cs:217`, `Sorting/ItemFilter.cs:101,105`.
- `ContainsItem` — `MagicCache.cs:45`.

Di BL, `RecipeGroup` adalah `readonly partial struct` proxy. API hanya menyediakan `Contains(int)`, `ValidItems` bertipe `GameObject`, `recipeGroups` bertipe `GameObject`, dan `GetGroupFakeItemId()`. Tidak ada indexer dictionary. Ini memblokir bagian recipe simulation, filter group, dan tag handler. Perlu adapter registry sendiri atau akses reflection ke `RecipeLoader.GroupById`/`GroupByKey` yang internal; sebelum itu diputuskan, bagian ini **BLOCKER**.

### 4. `RecipeLoader` callback/consume/decraft tidak publik

`RecipeLoader.RecipeAvailable` ada dan dipakai (`AvailableRecipeObjects.cs:55`, `CraftingGUI.cs:1553,1980`). Yang tidak ada di API/source publik:

- `RecipeLoader.DecraftAvailable` — `ShimmerMetrics.cs:150`
- `RecipeLoader.ConsumeIngredient` — `ShimmerMetrics.cs:177`
- `RecipeLoader.ConsumeItem` — `CraftingGUI.cs:1282`
- `RecipeLoader.OnCraft` — `CraftingGUI.cs:1103,1135,1138,1218,1221`

Efek: shimmer/decraft dan craft callback harus diimplementasikan ulang memakai `Recipe`/`Item` API yang tersedia, atau ditunda. Jangan mengandalkan method internal tML.

Terkait: `Recipe.customShimmerResults` di BL bertipe `GameObject`, sedangkan source memperlakukannya sebagai `List<Item>` di `Common/Systems/Shimmering/Decraft.cs:14` dan `ShimmerMetrics.cs:169`. Perlu konversi ke `GameArray<Item>`/list proxy atau akses reflection; ini masuk paket shimmer/decraft yang ditunda.

### 5. `ItemIO.SendModData` / `ReceiveModData`

`Common/IO/NetCompression.cs:67` memakai `ItemIO.SendModData(item, modWriter)` dan `:125` `Utility.UnsafelyReceiveModData`. BL `ItemIO` hanya punya `Save`, `Load`, `Send`, `Receive` (source mirror `Terraria/ModLoader/IO/ItemIO.cs`); `SendModData`/`ReceiveModData` tidak ada. Ini memblokir format network storage unit dan audit packet yang memakai mod data item. Perlu adapter serialisasi atau mengganti format paket.

### 6. Tipe `Unloaded*` tidak ada

Dipakai di:

- `CrossMod/StorageAggregatorLoader.cs:147` (`UnloadedPrefix`)
- `CrossMod/StorageAggregatorLoader.cs:149,206` (`UnloadedGlobalItem`)
- `Components/TEStorageHeart.cs:956` (`UnloadedGlobalItem`)
- `Common/Global/GUITooltips.cs` (terkait global item)

BL hanya punya `UnloadedAccessorySlot`; tidak ditemukan `UnloadedItem`, `UnloadedGlobalItem`, atau `UnloadedPrefix`. Ini bukan sekadar rename: fitur penyimpanan item dari mod yang sudah di-unload tidak punya representasi. Pilihan: hapus fitur, buat placeholder item sendiri, atau simpan data mentah. Sampai diputuskan, komponen storage yang mendukung unloaded item **BLOCKER**.

### 7. UI helper hilang

- `UIToggleImage`: 36 hit/7 file, termasuk `UI/UIToggleLabel.cs:11`, `UI/EnvironmentGUIToggleLabel.cs:17`, `UI/States/StorageUIState.cs`, `UI/States/CraftingUIState.cs`. Tidak ada di API/source mirror.
- `UIAutoScaleTextTextPanel<T>`: `UI/UILoadingProgress.cs:14,39`. `Terraria.ModLoader.UI` di BL hanya berisi `UICommon`.
- `Terraria.ModLoader.UI` helper lain yang dipakai UI loading/progress tidak terlihat.
- `Main.hidePlayerCraftingMenu`: `Common/Systems/MagicUI.cs:158,529`; BL punya `Main.craftingHide`, jadi ini adaptasi, bukan blocker permanen.
- `PlayerInput`: `MagicUI.cs:61-66,84-89,108-113`; `StorageAccess.cs:157-159`; `UISearchBar.cs:209`. API/source mirror BL tidak mengekspos class `Terraria.GameInput.PlayerInput`, meskipun `TriggersSet` proxy ada. Tanpa shim input, UI fokus/IME dan storage access tidak bisa kompilasi.

### 8. `BuildInfo`/versi tML

`CheckModBuildVersionBeforeJIT.cs:27-28` memakai `Mod.TModLoaderVersion` dan `BuildInfo.tMLVersion`; keduanya tidak ditemukan di API/source mirror BL. `PreJITFilter` sendiri ada. Version gate harus dihapus, diganti konstanta BL, atau dibuat no-op. Ini blocker kecil tetapi menyentuh bootstrap.

### 9. `ItemLoader.ModifyTooltips` dan signature tooltip

- `Sorting/ItemSorter.cs:401` memanggil `Main.MouseText_DrawItemTooltip_GetLinesInfo` dengan 10 argumen. API BL mensyaratkan 12 argumen, termasuk `materialsLine`, `setBonusLine`, `setBonusColour`, `sharedLine`, dan array `GameArray<GameString>`/`GameArray<bool>`.
- `ItemSorter.cs:495` memakai `ItemLoader.ModifyTooltips`, yang tidak ada sebagai method statis publik. Yang tersedia hanya hook virtual `GlobalItem.ModifyTooltips` dan `ModItem.ModifyTooltips`.
- Efek: fitur search tooltip di sorting tidak bisa dipindah apa adanya. Perlu rewrite pengumpulan tooltip manual atau buang fitur search by tooltip.

### 10. Signature `Chest.VisualizeChestTransfer`

`Common/Systems/Netcode.cs:106` mengirim `(Vector2, Vector2, ContentSamples.ItemsByType[oldType], oldStack - item.stack)` — argumen ketiga `Item`, keempat `int`. API BL hanya punya `VisualizeChestTransfer(Vector2, Vector2, int itemType, Chest.ItemTransferVisualizationSettings settings)`. Perlu adaptasi ke settings object dan `int` item type, atau hapus visual transfer.

### 11. `TileLoader.AdjTiles`

`Utility.cs:518` dan `CraftingGUI.cs:2338` memakai `TileLoader.AdjTiles(player, tileType)`. API BL hanya punya `GlobalTile.AdjTiles(int type)` (virtual) dan field `ModTile.AdjTiles`; tidak ada static `TileLoader.AdjTiles(Player, int)`. Perlu helper manual yang mengisi `player.adjTile` dari `TileLoader.GetTile(type)?.AdjTiles`. Dampak terbatas (2 call site).

### 12. `BitsByte` hanya punya field `value`

API BL `BitsByte` hanya `field byte value`. Source memakai constructor 8 bool, `op_Implicit`, dan indexing di banyak tempat, misalnya:

- `Players/StoragePlayer.cs:241-263`
- `Common/Systems/StorageWorld.cs:405-431`
- `NetHelper.cs:1256-1267,1867-1928`
- `Common/Systems/Auditing/AuditSystem.cs:986-1008`
- `Common/Systems/Auditing/SecurityNetworkModification.cs:48-74`
- `CrossMod/Calls/OneOfMany.cs:22,33,44,89,99,109`

Ini bukan blocker konseptual; bisa diganti helper byte bitmask. Tetapi sentuh network dan save format, jadi harus satu gelombang dengan adapter serialisasi.

### 13. `Item.Globals`, `EntityGlobalsEnumerator`, dan `ItemLoader.HookNetReceive`

`Common/Global/GUITooltips.cs:55` dan `CrossMod/StorageAggregatorLoader.cs:202` memakai `item.Globals.GetEnumerator()`. BL hanya punya `EntityGlobals` (`IReadOnlyList<GlobalItem>`); ganti ke `item.EntityGlobals`.

Dua helper internal tML lain juga tidak ditemukan:

- `EntityGlobalsEnumerator<GlobalItem>` — `Common/Global/GUITooltips.cs:55`, `Utility.cs:645`.
- `ItemLoader.HookNetReceive.Enumerate` — `Utility.cs:645`.

Keduanya bisa diganti `foreach` atas `EntityGlobals` dan `ItemIO.Receive`, tetapi method yang memakainya (`Utility.SafelyLoadItem`/net receive helper) harus diuji ulang karena urutan hook global item bisa berubah.

### 14. `ITagHandler`/`TextSnippet` proxy

`TagHandlers/RecipeGroupTagHandler.cs:16` menurunkan `ITagHandler`; `:18` menurunkan `TextSnippet`; `:96` memanggil `ChatManager.Register<T>`; `:101` mengakses `ChatManager._handlers` sebagai `ConcurrentDictionary`. Di BL, `ITagHandler` dan `TextSnippet` adalah `struct` proxy (API `Terraria.UI.Chat`), `ChatManager` tidak punya `Register`, dan `_handlers` hanya `GameObject`. Custom tag handler tidak bisa diporting dengan subclass. Fitur ini harus ditunda atau dihilangkan.

### 15. IL/MonoMod edits

`Edits/*` 15 file. Yang punya padanan `On_*` dan layak dicoba:

| File | Target yang terlihat | Status |
|---|---|---|
| `BiomeGlobeDetour.cs` | `On_Recipe.FindRecipes` | **ADAPT** |
| `CatchExtraCraftsDetour.cs` | `On_Player.QuickSpawnItem_IEntitySource_int_int` | **ADAPT** |
| `CursorLogicDetours.cs` | `On_Main.DrawInterface_36_Cursor` | **ADAPT** |
| `ItemSlotDetours.cs` | hook `On_ItemSlot` (hover/click/override) | **ADAPT** |

Yang memakai IL/MonoMod atau private reflection dan tidak punya padanan langsung:

`ItemCraftAchievementHijackILEdit`, `ItemToStorageCursorOverrideILEdit`, `ItemTransferParticleMoreEatingILEdit`, `MarshmallowStickILEdit`, `NearbyEffectsBlockingDuringPylonScanningDetour` (MonoMod hook + `TileLoader` reflection), `OpCommandCodeSendHandlerILEdit`, `PityDropsDynamicPercentageILEdit`, `QuickStackILEdit`, `RecipeCheckingILEdit` (ILHook ke `RecipeLoader.AddRecipes`/`PostAddRecipes` private), `ShimmerHelperILEdits`, `SolidTopCollisionHackILEdits`.

BL hanya menyediakan hook generated `On_*`; tidak ada MonoMod/IL injection. 11 file ini **DEFER/BLOCKER** sampai ada desain ulang fitur.

## Risiko runtime/logika

1. **`Item`/`Player`/`NPC` adalah handle struct, bukan class.** Ini mengubah null check, copy, array, dan umur objek. Contoh paling berbahaya: `new Item()` di `TagHandlers/RecipeGroupTagHandler.cs:112` dan pola `new Item()` lain; di BL constructor parameterless adalah handle null, bukan item baru. Gunakan `new Item(type)`/`Item.New()`/`Item.NewItem` sesuai konteks. `Player?` di `SecuritySystem` juga menjadi `Nullable<Player>`, bukan referensi nullable.
2. **`Main.recipe` adalah `GameArray<Recipe>`.** Source mirror BL mengimplementasikan `IEnumerable<T>` dan indexer, jadi `.Take`/`foreach` secara umum bisa; tetapi API dump tidak menampilkan itu. Jangan menganggap semua LINQ pada `GameArray` otomatis aman untuk tipe non-unmanaged; `GameArray<T>` mensyaratkan `T : unmanaged`.
3. **`ContentSamples.ItemsByType` bukan `Dictionary`.** Tipe ini `ItemSamples` dengan `ContainsKey`/`TryGetValue`/indexer, tanpa `.Keys`/`.Values`. `MagicCache.cs:243` harus diubah.
4. **`RecipeGroup.ValidItems`/`recipeGroups` adalah `GameObject`.** Tidak ada enumerasi/indexer di API. Ini memblokir recipe simulation, filter group, dan tag handler; perlu registry/adapter.
5. **`Main.ActivePlayers` ada di source mirror BL** (meski API dump tidak konsisten). `StorageWorld.cs:352,377` bisa dipertahankan, tetapi enumerasi pemain saat server/multiplayer harus diuji.
6. **`Main.ActiveWorldFileData` adalah `WorldFileData`, bukan `FileData`.** Cast di `AuditSystem.cs:64,1363` dan `PacketIntersceptor.cs:33` harus diganti akses property langsung (`Path`, `Name`) atau `FileData.From`.
7. **Format paket `ModPacket`/`BinaryWriter`.** `NetHelper` memakai `GetPacket(256)`, `BitsByte`, `ItemIO`, dan custom `MessageType`; BL punya `ModPacket` turunan `BinaryWriter`, tetapi layout data harus diverifikasi satu per satu. Jangan menganggap kompatibel hanya karena tipe `ModPacket` ada.
8. **`SecuritySystem`/`StoragePlayer` memakai nullable dan state player.** `Player?`/`LocalizedText?` serta handle struct dapat mengubah arti null. Perlu audit runtime setelah compile.
9. **`Unload` tidak dijamin dipanggil BL.** `MagicStorageMod.Unload` membersihkan GUI, loader, config, dan static `CheckModBuildVersionBeforeJIT` (`MagicStorageMod.cs:45-58`). Kalau BL tidak memanggilnya, static state bisa tertinggal antar reload. Ini harus diganti dengan lifecycle BL atau pembersihan idempoten.
10. **`IValidate` berjalan di `PostSetupContent`.** `LateTypeValidator` memakai `ModContent.GetContent` dan `LoaderUtils.ForEachAndAggregateExceptions`; `ModContent.GetContent` hilang. Urutan validasi juga harus dipastikan setelah tier/core terdaftar.
11. **Tier graph punya bug yang sudah terkonfirmasi.** `StorageUnitTier.RemoveAllConnections` (`:208-229`) membersihkan `_canBeUpgradedBy` milik tier itu dan menambahkan blacklist untuk next tier, tetapi tidak menghapus `this` dari `_canBeUpgradedBy` tier sebelumnya. `BaseStorageUnitItem.AddRecipes` (`Items/BaseStorageUnitItem.cs:43`) tetap membuat resep dari `Tier.NextTiers` tanpa cek `CanUpgradeTo`, jadi edge/recipe bisa basi. `SetUpgradeableTo` (`:158-166`) menambahkan edge sebelum cek siklus dan tidak rollback saat exception. Porting 1:1 harus mempertahankan bug ini atau memperbaikinya secara eksplisit; jangan diam-diam mengubah semantics.
12. **Modifier berjalan setelah `Loading=false`.** `MagicStorageMod.cs:75-76` memanggil tier `PostSetupContent` lalu modifier. `StorageUnitTierLoader.PostSetupContent` men-set `Loading=false` (`:57-59`), jadi semua mutator graf akan throw kalau dipanggil dari modifier. Ini sesuai desain, tetapi berarti modifier tidak boleh memanggil `SetUpgradeableTo`/`RemoveConnections`; hanya `StorageTierModifier.ModifyUpgradeConnections` yang dipanggil.
13. **`ExampleStorageTierModifier` inert** karena `[Autoload(false)]` (`Examples/ExampleStorageTierModifier.cs:6`), jadi bukan bukti runtime modifier berjalan.
14. **Threading + tML.** `Common/Threading` aman secara C#, tetapi sorting/cache berjalan paralel dan menyentuh `Item`/`Recipe`/`Main` state. BL handle struct dan `GameArray` tidak otomatis thread-safe; pastikan akses main-thread atau snapshot.
15. **Decompiled artifacts.** Banyak komentar `//IL_... Unknown result type` dan cast eksplisit `((ModItem)this)` adalah hasil decompile, bukan kode asli. Jangan menganggap cast itu bagian desain; rapikan saat port.
16. **Shimmer/decraft.** `recipe.customShimmerResults` bertipe `GameObject`; `RecipeSets`/`Main.recipe` ada, tetapi `RecipeLoader.DecraftAvailable`/`ConsumeIngredient` tidak. Decraft bisa menghasilkan item yang berbeda dari tML kalau diimplementasikan ulang tanpa kondisi yang sama.
17. **Tag handler.** `RecipeGroupTagHandler` bukan fitur inti storage; kalau dipaksakan lewat proxy struct akan menghasilkan crash atau snippet tidak bisa digambar. Defer sampai ada mekanisme chat custom.
18. **Soft dependency.** `Stations` memakai Fargowiltas; `SerousCommonLib` adalah hard dependency source. Keduanya harus null-safe dan tidak boleh membuat load gagal di lingkungan tanpa mod tersebut.

## Sistem yang siap dipindah lebih dulu

Kategori **DIRECT** (relatif aman, tetap perlu compile check):

- `Common/Threading/*` (8 file): `ConcurrentIndex`, `Work`, `WorkManager`, `IndexedWork`, message structs. Hanya `System.Threading`/`Task`/`Interlocked`.
- `_Global/*` (2 file generated readonly list/array helper).
- `Properties/AssemblyInfo.cs`.
- `Configs/*` (2 file): `MagicStorageConfig`, `MagicStorageServerConfig`; cek `ConfigScope`/`LocalizedText` saja.
- Sebagian `Common/IO`: `BitBuffer128`, `DataSizeTracker`, `ItemPrefixTracker`, `ItemTypeTracker`, `ReadWriteExtensions`, `ValueReader`, `ValueWriter`, `WorldHeightTracker`, `WorldWidthTracker` — logika buffer murni, terpisah dari `NetCompression`.
- Sebagian `Sorting`: comparator (`CompareID`, `CompareName`, `CompareValue`, `CompareQuantityAbsolute`, `CompareQuantityRatio`, `CompareDamage`, `CompareDps`) tidak memakai API UI; `ItemSorter`/`ItemFilter` tetap **ADAPT**.
- `Common/Systems/StringScrambling`, `Common/Systems/NetworkActionResult`, `NetworkReportCategory` — logika kecil, tanpa UI.
- `Stations` sebagian besar `ModItem`/`ModTile` biasa; bisa dipindah setelah base item/recipe tersedia.
- `Common/Commands` sebagian besar `ModCommand`; butuh permission/player API, bukan UI.

## Sistem yang butuh adapter/rewrite

- **Storage data model**: `Components/TEStorageHeart`, `TEStorageCenter`, `TEStorageUnit`, `TEAbstractStorageUnit`, `StorageComponent`, `StorageConnector`, `StorageAccess`, `TECraftingAccess`. Sudah diaudit; yang perlu ditambal: `Unloaded*`, `ModPacket`, `Item` handle, `PlayerInput`.
- **CrossMod storage**: tier graph dan modifier. Perbaiki `ModContent.GetContent` dan pertahankan semantics loading/cycle.
- **Items**: base item + validasi `LateTypeValidator`; tambahkan adapter `GetContent<T>`.
- **MagicCache + RecurrentRecipes + Sorting + Shimmering**: satu paket karena saling bergantung pada `RecipeGroup`, `RecipeLoader`, `ContentSamples`, `Condition`.
- **Netcode/StorageWorld/SecuritySystem**: format `ModPacket`, `BitsByte`, `ItemIO`, `FileData`, `Player` handle.
- **Auditing**: `AuditItemTable`, `AuditSystem`, `PacketIntersceptor`, `AuditEntry`; tunda setelah storage/netcode.
- **UI**: port `SerousCommonLib` UI subset dulu (`TextInputBar`, `EnhancedItemSlotV2`, `BaseClippedList`, `NewUISlotZone`, `NewUIList`, `UIDragablePanel`), lalu `UIToggleImage`/`UIAutoScale...` shim, lalu `MagicUI` input shim.
- **Edits**: 4 detour `On_*` dicoba; 11 IL/MonoMod ditunda atau didesain ulang.
- **TagHandlers**: tunda/rewrite; jangan subclass proxy struct.
- **Examples**: setelah base tier/core/unit; `ExampleStorageTierModifier` tetap inert.

## Sistem yang ditunda

Ditunda sampai ada keputusan desain atau API BL bertambah:

1. Seluruh `Edits` IL/MonoMod: achievement craft, cursor override, particle eating, marshmallow, pylon nearby effects, op command code, pity drops bestiary, quick stack, recipe checking, shimmer helper, solid-top collision.
2. `TagHandlers/RecipeGroupTagHandler` (custom chat snippet).
3. Fitur unloaded item (`UnloadedItem`/`UnloadedGlobalItem`/`UnloadedPrefix`) — hapus atau ganti placeholder.
4. Auditing subsystem (44 file) sampai storage/netcode stabil; bukan blocker untuk gameplay dasar.
5. `Shimmering` decraft yang membutuhkan `RecipeLoader.DecraftAvailable`/`ConsumeIngredient`; shimmer transform dasar bisa lebih dulu.
6. Fitur UI yang bergantung pada `PlayerInput`/IME dan `Terraria.ModLoader.UI` sampai shim input selesai.
7. `PityDrops` bestiary integration (bergantung IL edit).
8. Dynamic aggregator/call functions yang bergantung pada `RecipeGroup`/unloaded item; API call dasar bisa didahulukan.

## Urutan implementasi yang disarankan

**Stage 0 — Compatibility layer dan keputusan API**

- Buat folder `Compat/` berisi helper: `GetContent<T>()`, `BitsByteCompat`, `RecipeGroupCompat`, `ItemIOCompat`, `InputCompat`, `TooltipCompat`.
- Putuskan cara mengakses `RecipeGroup` by ID: registry sendiri, reflection ke `RecipeLoader.GroupById`, atau buang fitur group recursion. Ini keputusan arsitektur, bukan detail port.
- Putuskan nasib unloaded item dan tag handler.
- Ganti version gate `BuildInfo`/`TModLoaderVersion` dengan konstanta/no-op.

**Stage 1 — Fondasi yang tidak menyentuh UI**

- `Common/Threading`, `_Global`, `Configs`, `Common/Systems/StringScrambling`, `Common/IO` non-network.
- `Stations` yang tidak butuh recipe kompleks.
- `Common/Commands` setelah permission API jelas.
- Compile check pertama; target: tidak ada error karena tML dasar.

**Stage 2 — Storage data model dan item**

- `CrossMod/Storage` tier + loader + modifier; adapter `GetContent<T>`.
- `Components` storage core/heart/center/unit/access/crafting; adapter `Unloaded*`, `ModPacket`, `Point16`, `Item` handle.
- `Items/BaseStorage*`, core/unit/upgrade/access/security; `LateTypeValidator`.
- Uji load/save dunia dan penempatan unit tanpa UI.

**Stage 3 — Recipe/cache/sorting/shimmer**

- `MagicCache`, `MagicRecipes`, `RecurrentRecipes`, `Sorting`, `Shimmering`.
- Implementasi ulang tooltip search (`ItemSorter`) atau matikan sementara.
- Adapter `Condition.InAether`, `RecipeGroup`, `RecipeLoader` consume/decraft.
- Uji craft, decraft, filter, search, dan shimmer di dunia kosong.

**Stage 4 — Network, world, security, player**

- `NetHelper`, `Netcode`, `StorageWorld`, `SecuritySystem`, `Players/StoragePlayer`, `SecurityPlayer`.
- Ganti `BitsByte`, `ItemIO.SendModData`, `FileData`, `Chest.VisualizeChestTransfer`.
- Uji multiplayer: deposit/withdraw, sync heart, password/network, audit packet.

**Stage 5 — UI**

- Port subset `SerousCommonLib.UI` + `API.Input` + `API.Iterators`.
- Shim `UIToggleImage`, `UIAutoScaleTextTextPanel`, `Terraria.ModLoader.UI`, `PlayerInput`, `Main.hidePlayerCraftingMenu`.
- Port `UI/States`, `UI/History`, `UI/Security`, `UI/Selling`, `UI/Shimmer`.
- Uji resize, scroll, search, tooltip, focus/IME, closing UI.

**Stage 6 — Edits yang aman**

- Coba 4 `On_*`: `BiomeGlobeDetour`, `CatchExtraCraftsDetour`, `CursorLogicDetours`, `ItemSlotDetours`.
- Untuk 11 IL edit: tandai deferred; jangan paksakan ILHook karena BL tidak menyediakan.
- Uji regresi crafting, cursor, quick stack, achievement.

**Stage 7 — Audit/opsional**

- Auditing, pity drops bestiary, tag handler, fitur unloaded item, dynamic aggregator lanjutan.
- Dokumentasikan fitur yang hilang dan behavior yang berubah.

## File yang belum diaudit memadai

Bagian ini jujur: tidak semua 491 file dibaca baris per baris. Yang belum memadai:

- `Common/Systems/Auditing/*` (44 file): hanya `AuditSystem`, `AuditEntry`, `AuditFile`, `AuditItemTable` yang dibaca representatif; 40 file lain belum.
- `Common/Systems/RecurrentRecipes/*` (16): `AvailableRecipeObjects`, `CraftResult`, `CraftingSimulation` sampled; 13 file lain belum.
- `Common/Systems/Shimmering/*` (13): `ShimmerMetrics`, `CoinLuck`, `CoinLuckReport` sampled; 10 file lain belum.
- `Common/IO/*` (11): hanya `NetCompression` dan sebagian tipe buffer; 8 file lain belum.
- `Common/Players/*` (4), `Common/Global/*` (3), `Common/DropRules/*` (3), `Common/Commands/*` (8): sebagian besar hanya header/usage, belum line-by-line.
- `Items/*` (65): base class, core/unit/upgrade, access, security sampled; item dekoratif/error/config/shimmer belum semua.
- `CrossMod/*` (91): storage, option, aggregator, default tier sampled; 17 call function dan 6 call base belum semua.
- `Sorting/*` (22): `ItemSorter`, `ItemFilter` sampled; 20 comparator/enumerator lain belum.
- `Stations/*` (17): `CombinedStationsItem/Tile` dan beberapa item sampled; altar/varian lain belum.
- `UI/*` (75): `MagicUI`, `UISearchBar`, `NewUISlotZone`, `MagicStorageItemSlot`, `BaseStorageUI`, `UIToggleLabel`, `UILoadingProgress`, `RecipeHistoryPanel` sampled; puluhan draw/layout/dropdown/popup belum.
- `Players/StoragePlayer.cs` dan `SecurityPlayer` belum seluruhnya; hanya bagian BitsByte/akses storage.
- `NPCs/*` (2), `Modules/*` (4), `Configs/*` (2), `Examples/*` (6), `_Global/*` (2): baru surface.
- `Edits/*` (15): target hook dan jenisnya sudah dipetakan, tetapi isi IL/manipulator tidak diverifikasi semantik satu per satu.
- Tujuh file yang disebut sudah diaudit sebelumnya tidak dibaca ulang; hanya tiga report lama yang ditemukan.

## Kesimpulan

Magic Storage 2025.7 **tidak bisa diporting sebagai copy-compile**. Yang paling menentukan bukan satu API kecil, tetapi kombinasi:

1. `SerousCommonLib` + UI/input internal,
2. `Edits` IL/MonoMod,
3. perbedaan fundamental `Item`/`Player` handle struct,
4. `RecipeGroup`/`RecipeLoader` yang tidak mengekspos koleksi dan callback,
5. `Unloaded*` yang tidak ada,
6. `ItemIO.SendModData`/`BitsByte`/`ModPacket` format.

Subsystem yang paling realistis didahulukan: Threading, Configs, `_Global`, lalu storage data model, lalu recipe/cache, lalu netcode, baru UI. Fitur yang harus ditunda: IL edits, tag handler, unloaded item, auditing, dan decraft/shimmer yang bergantung pada `RecipeLoader` internal.

Tidak ada perubahan source, commit, build, atau deploy yang dilakukan dalam audit ini.
