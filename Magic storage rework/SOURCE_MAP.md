# SOURCE_MAP.md

Pemetaan awal (statis). Status: Audited = sudah dilihat di audit source; Pending = belum diaudit mendalam; NEEDS INVESTIGATION = dependency/entanglement belum diputuskan.

| Fitur MSR | Source original (aktual) | Admin reference (aktual) | Dependency / catatan | Status |
|---|---|---|---|---|
| Storage Heart (tile/TE) | `Components/StorageHeart.cs`, `Components/TEStorageHeart.cs`, `Components/StorageAccess.cs`(akses), `Components/TEStorageComponent.cs` | `Content/Tiles/StorageTiles.cs`, `Content/TileEntities/StorageEntities.cs` | Butuh `TEStorageCenter.cs`, `StorageComponent.cs`; original heart punya banyak fitur out-of-scope (remote/security/audit) yang ter-entangle | Audited (statis) |
| Storage Unit (tile/TE) | `Components/StorageUnit.cs`, `Components/TEStorageUnit.cs`, `Components/TEAbstractStorageUnit.cs` | `Content/Tiles/StorageTiles.cs`, `Content/TileEntities/StorageEntities.cs`, `Common/Storage/ItemStore.cs` | `ItemIO`/persistensi item; framing/tier; jangan pakai ItemStore admin sebagai format final | Audited |
| Storage Access (tile/TE/UI) | `Components/StorageAccess.cs`, `Components/TEStorageAccess.cs`, `UI/GUIs/StorageGUI*.cs`, `UI/States/StorageUIState.cs`, `UI/StoragePages.cs` | `Common/UI/StorageUIState*.cs`, `Common/Systems/StorageSystem.cs` | Search/filter/sort/deposit/withdraw; banyak dependency UI umum | Audited (awal) |
| Crafting Unit (tile/TE/UI) | `Components/CraftingAccess.cs`, `Components/TECraftingAccess.cs`, `CraftingGUI.cs`, `UI/GUIs/CraftingGUI*.cs`, `UI/States/CraftingUIState.cs` | `Common/Storage/Recipes.cs`, `Common/Storage/Transfer.cs`, `Common/UI/StorageUIState*.cs` | Recipe/station logic, item consume; original terhubung ke decrafting/security di beberapa tempat | NEEDS INVESTIGATION |
| Connector Pipe / network | `Components/StorageConnector.cs`, `Components/TEStorageComponent.cs`, `Components/TEStorageCenter.cs`, `Components/TEStoragePoint.cs` | `Common/Storage/NetworkScan.cs`, `Common/Game/NetworkAccess.cs` | Original pakai component graph/link; admin pakai flood-fill on demand. Perlu pilih pendekatan yang aman di BunnyLoader | Audited (awal) |
| Storage Upgrade | `Items/Upgrade*.cs` (lihat `Items/`), `Components/TEStorageUnit.cs` (upgrade path), `UI/GUIs/*` | `Content/Items/StorageUpgrades.cs`, `Common/Storage/StorageDefs.cs` | Tier/capacity harus 1:1 original | Pending |
| Item persistence | `Common/Utils/Utility.ItemIO.cs`, `Components/TEStorageUnit.cs` | `Common/Storage/ItemStore.cs` (contoh buruk untuk final), `Common/Net/NetItems.cs` | Phase 0: `ItemIO.Save/Load` ada di BunnyLoader source. Perlu safe-load wrapper | Audited |
| UI input mobile | `UI/*` original (referensi perilaku) | `Common/Systems/StorageSystem.cs` (`BlockTouchUnder`) | BunnyLoader `GUIInputRegionManager` dipakai source tapi deklarasi tidak ada di API ref lokal; runtime UNTESTED | Audited (Phase 0) |
| Save/load TileEntity | `Components/TEStorageComponent.cs`, `Components/TEAbstractStorageUnit.cs`, `Components/TEStorageUnit.cs` | `Content/TileEntities/StorageEntities.cs` | BunnyLoader TileEntityHooks call site VERIFIED source; runtime UNTESTED | Audited (Phase 0) |

## File original terpilih yang jadi dependency infra (perlu keputusan)
- `StoragePlayer.cs`, `MagicStorageConfig.cs` (dipertahankan karena direferensikan luas).
- UI helper umum (`UI/OptionButtonChoice.cs`, `UI/UIDropdownMenu.cs`, `UI/UIDropdownElementRowContainer.cs`) dipertahankan.

## Out-of-scope tapi masih direferensikan oleh source terpilih
- Decrafting, Environment, Security, Remote/Portable, Creative, NPC/Golem, Selling/Shimmer. (lihat SOURCE_SELECTION.md)
