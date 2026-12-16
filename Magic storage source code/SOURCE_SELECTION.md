# SOURCE_SELECTION.md

## Tujuan
Menyalin source/aset original Magic Storage yang relevan untuk 5 komponen MSR, tanpa copy membabi buta, tanpa mengubah source original.

## Sumber
- Original: `/storage/emulated/0/Download/SteamWorkshop/Mods/Magic Storage/MagicStorage/` (541 file, 5.3M total, dicek saat seleksi)
- Admin: `/storage/emulated/0/Download/magicstorage.bl` (ZIP, 167 entries)

## Metode seleksi original
- COPY (bukan MOVE), struktur direktori dipertahankan.
- Exclude build/temp: `*.dll`, `*.pdb`, `*.user`, `bin/obj/.vs/.git`.
- Exclude fitur out-of-scope berdasarkan pola nama/path: RemoteAccess/PortableAccess/Locator, Decrafting, EnvironmentAccess, CreativeStorageUnit, Security/Operator/PityLoot, Golem/NPC, BiomeGlobe/SnowBiomeEmulator, Selling/Shimmer, CrossMod, Edits, Modules, Examples.
- Tambah balik infra dependency yang jelas dibutuhkan oleh core: `StoragePlayer.cs`, `MagicStorageConfig.cs`, `UI/OptionButtonChoice.cs`, `UI/UIDropdownMenu.cs`, `UI/UIDropdownElementRowContainer.cs`.

## Hasil seleksi original
- Dipilih: **374 file**, **1,880,406 bytes** (dari 541 file source).
- Dikecualikan: 172 file (termasuk 3 build/temp + 169 pola out-of-scope).
- Verifikasi: manifest SHA-256 dibuat saat copy (`/data/local/tmp/opencode/ms_selected_manifest.json` di lingkungan kerja) dan copy dilakukan file-per-file dari source lokal.

## Yang sengaja dikecualikan (ringkas)
- Build/temp: `MagicStorage.dll`, `MagicStorage.pdb`, `MagicStorage.csproj.user`.
- Out-of-scope fitur: Decrafting GUI/full flow, Environment Access, Remote/Portable/Locator, Security system, Creative Storage Unit, Golem/NPC, BiomeGlobe/SnowBiomeEmulator, Selling/Shimmer UI, CrossMod integration, Edits/Modules/Examples.

## Dependency / entanglement (NEEDS INVESTIGATION)
File yang masih ada di seleksi tetapi mereferensikan simbol out-of-scope (bukti grep):
- `StoragePlayer.cs` direferensikan 24 file core (termasuk CraftingGUI/StorageGUI/MagicUI) -> **dipertahankan**.
- `MagicStorageConfig.cs` direferensikan 29 file -> **dipertahankan**.
- `DecraftingGUI` direferensikan 7 file terpilih (mis. `MagicStorageMod.cs`, `MagicUI.cs`, `UICraftingStateButtonBase.cs`).
- `EnvironmentGUI/EnvironmentAccess` direferensikan beberapa file (`MagicUI.cs`, `TEStorageCenter.cs`, dll).
- `SecuritySystem` direferensikan 15 file.
- `PortableAccess/RemoteAccess` direferensikan sebagian file.

Ini berarti source original memiliki coupling ke fitur out-of-scope. **Jangan ubah source original.** Saat porting MSR, perlu strategi: reimplementasi subset bersih atau stub terkontrol; tandai keputusan di DECISIONS.

## Admin reference selection
- Dipilih: **32 file**, **219,890 bytes** (dari 167 entries .bl).
- Fokus: ItemStore, NetworkScan, NetworkAccess, StorageDefs, Transfer/Recipes/Catalog, StorageSystem, Net wire files, TileEntities/Tiles/Blocks/Upgrades, UI state inti, manifest/magicstorage.cs.
- Tidak dipilih: RemoteAccess/Locator/Portable/Automaton/NPC/drops/stations non-scope/asset png non-esensial.
- Verifikasi: manifest SHA-256 `/data/local/tmp/opencode/ms_admin_manifest.json`.

## Catatan keamanan
- Source original dan arsip `.bl` tidak diubah.
- Tidak ada file ModSources disentuh.
- Tidak ada implementasi gameplay.
