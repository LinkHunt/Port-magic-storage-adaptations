# SOURCE_MAP.md

Pemetaan MSR (statis). Status: `SOURCE VERIFIED` = file/path ada dan sudah diaudit statis; `RUNTIME TESTED` = diuji in-game (belum ada); `NOT VERIFIED` = belum dibuktikan.

| Fitur MSR | Source original (path aktual) | Admin reference (path aktual) | Dependency | API BunnyLoader relevan (dari Phase 0) | Status |
|---|---|---|---|---|---|
| Storage Heart | `Components/StorageHeart.cs`, `Components/TEStorageHeart.cs`, `Components/TEStorageCenter.cs`, `Components/StorageComponent.cs`, `Components/TEStorageComponent.cs` | `Content/Tiles/StorageTiles.cs`, `Content/TileEntities/StorageEntities.cs`, `Common/Game/NetworkAccess.cs`, `Common/Storage/NetworkScan.cs` | Network resolve, tile entity lifecycle, koneksi ke unit/access/crafting | `ModTileEntity.SaveData/LoadData/IsTileValidForEntity`, `TileEntity.TryGet/ByPosition` (source-verified) | SOURCE VERIFIED; RUNTIME TESTED: no |
| Storage Unit | `Components/StorageUnit.cs`, `Components/TEStorageUnit.cs`, `Components/TEAbstractStorageUnit.cs` | `Content/Tiles/StorageTiles.cs`, `Content/TileEntities/StorageEntities.cs`, `Common/Storage/ItemStore.cs`, `Common/Storage/StorageDefs.cs` | Item storage, capacity/tier, save/load, framing | `ModTileEntity.SaveData/LoadData`, `ItemIO.Save/Load`, `TagCompound` (source-verified) | SOURCE VERIFIED; RUNTIME TESTED: no |
| Storage Upgrade | `Items/Upgrade*.cs` (lihat `Magic storage source code/original/SELECTED_FILES.txt`), `Components/TEStorageUnit.cs` | `Content/Items/StorageUpgrades.cs`, `Common/Storage/StorageDefs.cs` | Tier mapping, upgrade action, kapasitas unit | Item/tile API; perlu cek runtime | SOURCE VERIFIED (awal); RUNTIME TESTED: no |
| Connector Pipe / Network | `Components/StorageConnector.cs`, `Components/TEStorageComponent.cs`, `Components/TEStorageCenter.cs` | `Common/Storage/NetworkScan.cs`, `Common/Game/NetworkAccess.cs` | Graph/flood fill, owner resolution, 1-heart validation | Tile/world tile API, TileEntity lookup | SOURCE VERIFIED (awal); RUNTIME TESTED: no |
| Storage Access (deposit/withdraw/search/filter/sort) | `Components/StorageAccess.cs`, `Components/TEStorageAccess.cs`, `StorageGUI.cs`, `UI/GUIs/StorageGUI*.cs`, `UI/States/StorageUIState.cs`, `UI/StoragePages.cs`, `Sorting/*` | `Common/UI/StorageUIState*.cs`, `Common/Systems/StorageSystem.cs`, `Common/Storage/Transfer.cs` | Item list, transfer, UI state, sorting/filtering | `UIState/UIElement`, `GUIInputRegionManager.RegisterInputRegion` (PARTIALLY VERIFIED) | SOURCE VERIFIED (awal); RUNTIME TESTED: no |
| Crafting Unit | `Components/CraftingAccess.cs`, `Components/TECraftingAccess.cs`, `CraftingGUI.cs`, `UI/GUIs/CraftingGUI*.cs`, `UI/States/CraftingUIState.cs` | `Common/Storage/Recipes.cs`, `Common/Storage/Catalog.cs`, `Common/UI/StorageUIState*.cs` | Recipe selection, station scan, konsumsi bahan dari network | UI + item/recipe API | SOURCE VERIFIED (awal), NEEDS INVESTIGATION (entanglement decrafting/security); RUNTIME TESTED: no |
| Item persistence | `Common/Utils/Utility.ItemIO.cs`, `Components/TEStorageUnit.cs` | `Common/Storage/ItemStore.cs` (contoh tidak final), `Content/TileEntities/StorageEntities.cs` | identity/stack/prefix/mod/global data, safe-load | `ItemIO.Save/Load`, `ModItem.SaveData/LoadData`, `GlobalItem.SaveData/LoadData` (VERIFIED source, UNTESTED runtime) | SOURCE VERIFIED; RUNTIME TESTED: no |
| UI touch input | `UI/*` original + `Common/Systems/StorageSystem.cs` admin ref | `Common/Systems/StorageSystem.cs` (`BlockTouchUnder`), `Common/UI/UiScale.cs` | area panel/input region, cegah pass-through | `GUIInputRegionManager` (PARTIALLY VERIFIED), `UIInput.Capture()` auto-register | PARTIALLY VERIFIED; RUNTIME TESTED: no |

## Entanglement / NEEDS INVESTIGATION
- `StoragePlayer.cs` dan `MagicStorageConfig.cs` direferensikan luas oleh core (tetap dipilih).
- Referensi out-of-scope masih ada di source terpilih: DecraftingGUI (7 file), EnvironmentGUI/EnvironmentAccess (beberapa), SecuritySystem (15), Portable/Remote (sebagian), TEStorageCenter terkait Remote/Environment.
- Keputusan: tidak diubah di source original; ditangani saat fase implementasi MSR.

## Catatan
- Tidak ada nama/path fiktif; semua path merujuk ke file di repo/source yang diaudit.
- Status runtime semua komponen: NOT RUNTIME TESTED.
