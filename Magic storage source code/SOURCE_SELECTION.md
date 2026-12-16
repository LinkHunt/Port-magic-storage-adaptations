# SOURCE_SELECTION.md

## Status akses sumber (dicek aktual)
- Original: `/storage/emulated/0/Download/SteamWorkshop/Mods/Magic Storage/MagicStorage/` — **ACCESSIBLE** (541 file, 5.3M total).
- Admin: `/storage/emulated/0/Download/magicstorage.bl` — **ACCESSIBLE** (ZIP, 167 entries, 652196 bytes).
- Metode audit admin: inspeksi arsip ZIP penuh (`zipfile` list 167 entries) + baca file kunci dari ekstrak sementara `/data/local/tmp/opencode/bl_extract` (read-only). Arsip asli tidak diubah.

## Aturan seleksi
- COPY (bukan MOVE), struktur direktori dipertahankan, isi file original tidak diubah.
- Hanya file yang dibutuhkan untuk scope MSR: Storage Heart, Storage Unit, Storage Upgrade, Connector Pipe/network, Storage Access, Crafting Unit (+ dependency nyata).
- Exclude build/temp: `*.dll`, `*.pdb`, `*.user`, `*.cache`, `bin/obj/.vs/.git`, `Thumbs.db`, `.DS_Store`.
- Exclude fitur out-of-scope: Remote Access/Portable/Locator, Decrafting, Environment Access, Creative Storage Unit, Security/Operator/PityLoot, Golem/NPC, BiomeGlobe/SnowBiomeEmulator, Selling/Shimmer, CrossMod, Edits, Modules, Examples.
- Jangan porting/modifikasi source.

## Hasil seleksi original
- Dipilih: **374 file**, **1,880,406 bytes** (dari 541 file source).
- Dikecualikan: 172 file (3 build/temp + 169 pola out-of-scope).
- Hash verification: 374/374 SHA-256 cocok (source vs copy). Manifest: `Magic storage source code/original/SELECTED_FILES.txt` (path + sha256 + size).

### Kelompok file original terpilih (aktual)
| Kelompok | Jumlah file | Ukuran (bytes) | Alasan |
|---|---:|---:|---|
| `Components/` | 25 | 140,435 | Tile/TE inti: StorageHeart, StorageUnit, StorageAccess, CraftingAccess, StorageConnector, StorageComponent, TE* terkait. Fondasi network+tile entity. |
| `Common/` | 98 | 593,090 | Sistem/storage/IO/sorting/util/threading/UI state support yang direferensikan core. Termasuk `Common/Utils/Utility.ItemIO.cs` (persistence), systems storage/UI, global/tooltips, dsb. |
| `UI/` | 63 | 353,577 | UI states/GUIs/elements untuk Storage/Crafting, sorting/filtering, input/buttons. |
| `Items/` | 73 | 55,002 | Item/upgrade/komponen yang termasuk scope (Heart/Unit/Access/Crafting/Connector/Upgrades). |
| `Stations/` | 31 | 30,172 | Data/stasiun crafting yang relevan ke crafting/recipe integration (dependency crafting). |
| `Sorting/` | 8 | 46,829 | Sorting/filtering item list. |
| `Localization/` | 7 | 472,638 | Teks UI/nama item. |
| `Assets/` | 40 | 9,470 | Aset texture/UI kecil yang direferensikan. |
| `TagHandlers/` | 1 | 3,606 | Handler tag (dependency serialization/text). |
| `Properties/` | 1 | 403 | Metadata proyek source. |
| `(root)` | 27 | 175,184 | Entry mod/core helper (mis. `MagicStorageMod.cs`, `Utility.cs`, `StoragePlayer.cs`, `CraftingGUI.cs`, `StorageGUI.cs`, dll) yang direferensikan core. |

### Aset terpilih
- Semua aset yang lolos seleksi disalin bersama struktur original (termasuk `.png` texture tile/item/UI, icon, localization hjson, dsb). Total aset/image merupakan subset dari 374 file; lihat `SELECTED_FILES.txt` untuk path lengkap.

### Dependency antar file (ringkas)
- Components/TE* <-> Common systems + Utility.ItemIO (save/load item) + TileEntity hooks.
- StorageAccess/CraftingAccess UI <-> UI/GUIs + UI/States + UI/Elements + Common.Systems.MagicUI + StoragePlayer.
- Crafting <-> Stations + recipe logic + storage item lookup.
- Sorting/filter/search <-> Sorting/* + UI elements.

## File yang dikecualikan (dan alasan)
- Build/temp: `MagicStorage.dll`, `MagicStorage.pdb`, `MagicStorage.csproj.user`.
- Out-of-scope fitur: Decrafting (`DecraftingGUI*`, decrafting access), Environment (`EnvironmentGUI*`, `TEEnvironmentAccess*`), Remote/Portable/Locator (`RemoteAccess*`, `PortableAccess*`, `Locator*`), Security/Operator/PityLoot/SecuritySystem, Creative (`CreativeStorageUnit*`), Golem/NPC, BiomeGlobe/SnowBiomeEmulator, Selling/Shimmer UI/system, CrossMod, Edits (detours), Modules, Examples.
- Alasan: di luar 5 komponen MSR / out-of-scope eksplisit.

## Dependency/entanglement yang belum jelas (NEEDS INVESTIGATION)
File terpilih masih punya referensi simbol out-of-scope (bukti grep; source tidak diubah):
- `StoragePlayer.cs` direferensikan 24 file core -> dipertahankan (infra).
- `MagicStorageConfig.cs` direferensikan 29 file -> dipertahankan (infra/config).
- `DecraftingGUI` direferensikan 7 file terpilih (mis. `MagicStorageMod.cs`, `Common/Systems/MagicUI.cs`, `UI/UICraftingStateButtonBase.cs`, `UI/GUIs/StorageGUI.Refreshing.cs`).
- `EnvironmentGUI/EnvironmentAccess` direferensikan beberapa file (`MagicStorageMod.cs`, `Common/Systems/MagicUI.cs`, `Components/TEStorageCenter.cs`, `UI/States/EnvironmentUIState.cs` masih terpilih karena pola? [perlu cek saat implementasi]; referensi simbol tetap ada).
- `SecuritySystem` direferensikan 15 file.
- `PortableAccess/RemoteAccess` direferensikan sebagian file.
- `OptionButtonChoice.cs` punya referensi `MagicStorageConfig.GlowItemGlowingBrightness` (config) — perlu keputusan saat porting.

Keputusan porting untuk entanglement ini: **belum diambil**. Saat implementasi, pilih subset bersih/stub terkontrol tanpa mengubah source original.

## Hasil seleksi admin reference
- Arsip admin diperiksa menyeluruh (167 entries). Dipilih: **33 file** (termasuk audit doc) / 32 file referensi + 1 audit doc; referensi 219,890 bytes.
- Hash verification: 32/32 cocok. Manifest: `Magic storage source code/admin-reference/SELECTED_FILES.txt`.
- Fokus: ItemStore, NetworkScan, NetworkAccess, StorageDefs, Transfer/Recipes/Catalog, StorageSystem, Net wire files, TileEntities/Tiles/Blocks/Upgrades, UI state inti, manifest/magicstorage.
- Tidak dipilih (contoh): RemoteAccess/Locator/Portable/Automaton/NPC/drops/stations non-scope/asset png non-esensial, config UI, bin dll.

## Catatan keamanan
- Source original dan arsip `.bl` tidak diubah.
- `Magic storage rework/mod-skeleton/` tidak diubah.
- Tidak ada file `ModSources` Android disentuh.
- Tidak ada implementasi gameplay.
