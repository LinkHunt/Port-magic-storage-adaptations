# ASSET_AUDIT.md

Tanggal: 2026-12-16 (audit statis, tanpa integrasi/runtime)
Repository: `LinkHunt/Port-magic-storage-adaptations`
Sumber aset diaudit: `Magic storage source code/original/` (salinan selektif di repo)
Target mod (tidak diubah): `Magic storage rework/mod-skeleton/`

## Ruang lingkup
- MSR hanya: Storage Heart, Crafting Unit, Storage Access, Connector Pipe, Storage Upgrade.
- Storage Unit diperlakukan sebagai fondasi yang diperlukan komponen inti.
- Dikecualikan: NPC, Remote Storage, Remote Crafting, multiplayer, dan fitur luar scope.
- **Audit saja**: tidak ada aset disalin/dipindah/diubah/dihapus.

## Ringkasan
- Total aset teridentifikasi (png/hjson/json/rawimg): **114** file.
- PNG: 104, HJSON localization: 7, JSON metadata: 3.
- Belum ada integrasi aset ke mod-skeleton (mod-skeleton tidak diubah).

## Bukti format (sampel, terverifikasi lokal via inspeksi gambar)
Sampel ukuran/mode (PIL):
- `Components/StorageHeart.png` 36x36 RGBA
- `Components/StorageUnit.png` 216x360 RGBA (tile sheet/frame, bukan 36x36 tunggal)
- `Components/StorageAccess.png` 36x36 RGBA
- `Components/CraftingAccess.png` 36x36 RGBA
- `Components/StorageConnector.png` 72x72 RGBA
- `Components/StorageComponent.png` 36x36 RGBA
- `Assets/SortButtonBackground.png` 32x32 RGBA
- `Assets/SearchBar.png` 9x9 RGBA

## Pemetaan ke 5 komponen MSR
### Storage Heart
- Storage Heart (tile): 2 file
- Storage Heart (item): 1 file

### Storage Unit (fondasi)
- Storage Unit (tile/foundation): 2 file
- Storage Unit (item/foundation): 10 file

### Crafting Unit
- Crafting Unit (tile): 2 file
- Crafting Unit (item): 1 file
- Storage Access/Crafting Unit (UI): 36 file
- Crafting Unit dependency (station tile/item) - REVIEW scope: 14 file

### Storage Access
- Storage Access (tile): 2 file
- Storage Access (item): 1 file
- Storage Access/Crafting Unit (UI): 36 file

### Connector Pipe
- Connector Pipe / Component base (tile): 3 file
- Connector Pipe / Component (item): 2 file

### Storage Upgrade
- Storage Upgrade (item): 7 file
- Storage Upgrade/Core material (item): 8 file

### Lintas komponen / umum
- Localization (semua komponen): 7 file
- Mod icon (umum): 2 file
- Metadata (bukan aset runtime): 3 file
- REVIEW (UI umum/config/debug): 4 file

### Di luar scope / review exclude
- EXCLUDE (Portable Crafting Access, out-of-scope): 3 file
- EXCLUDE/REVIEW (tool/material, bukan 5 komponen inti): 4 file

## Tabel aset (lengkap)
| Klasifikasi | Status | Path sumber (repo) | Ukuran (bytes) | Target rekomendasi (jika diintegrasi nanti) | Catatan |
|---|---|---|---:|---|---|
| Connector Pipe / Component (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageComponent.png` | 355 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageComponent.png` |  |
| Connector Pipe / Component (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageConnector.png` | 186 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageConnector.png` |  |
| Connector Pipe / Component base (tile) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Components/StorageComponent.png` | 400 | `Magic storage rework/mod-skeleton/Assets/original/Components/StorageComponent.png` | Texture tile 2x2/1x1; perlu verifikasi cara load texture tile di BunnyLoader. |
| Connector Pipe / Component base (tile) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Components/StorageComponent_Highlight.png` | 142 | `Magic storage rework/mod-skeleton/Assets/original/Components/StorageComponent_Highlight.png` | Texture tile 2x2/1x1; perlu verifikasi cara load texture tile di BunnyLoader. |
| Connector Pipe / Component base (tile) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Components/StorageConnector.png` | 956 | `Magic storage rework/mod-skeleton/Assets/original/Components/StorageConnector.png` | Texture tile 2x2/1x1; perlu verifikasi cara load texture tile di BunnyLoader. |
| Crafting Unit (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/CraftingAccess.png` | 410 | `Magic storage rework/mod-skeleton/Assets/original/Items/CraftingAccess.png` |  |
| Crafting Unit (tile) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Components/CraftingAccess.png` | 455 | `Magic storage rework/mod-skeleton/Assets/original/Components/CraftingAccess.png` | Texture tile 2x2/1x1; perlu verifikasi cara load texture tile di BunnyLoader. |
| Crafting Unit (tile) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Components/CraftingAccess_Glow.png` | 247 | `Magic storage rework/mod-skeleton/Assets/original/Components/CraftingAccess_Glow.png` | Texture tile 2x2/1x1; perlu verifikasi cara load texture tile di BunnyLoader. |
| Crafting Unit dependency (station tile/item) - REVIEW scope | REVIEW / perlu keputusan | `Magic storage source code/original/Stations/CombinedFurnitureStations1Item.png` | 486 | `Magic storage rework/mod-skeleton/Assets/original/Stations/CombinedFurnitureStations1Item.png` | Station content; di luar 5 komponen inti, tapi berpotensi dependency crafting. Jangan integrasi tanpa keputusan scope. |
| Crafting Unit dependency (station tile/item) - REVIEW scope | REVIEW / perlu keputusan | `Magic storage source code/original/Stations/CombinedFurnitureStations1Tile.png` | 955 | `Magic storage rework/mod-skeleton/Assets/original/Stations/CombinedFurnitureStations1Tile.png` | Station content; di luar 5 komponen inti, tapi berpotensi dependency crafting. Jangan integrasi tanpa keputusan scope. |
| Crafting Unit dependency (station tile/item) - REVIEW scope | REVIEW / perlu keputusan | `Magic storage source code/original/Stations/CombinedFurnitureStations2Item.png` | 542 | `Magic storage rework/mod-skeleton/Assets/original/Stations/CombinedFurnitureStations2Item.png` | Station content; di luar 5 komponen inti, tapi berpotensi dependency crafting. Jangan integrasi tanpa keputusan scope. |
| Crafting Unit dependency (station tile/item) - REVIEW scope | REVIEW / perlu keputusan | `Magic storage source code/original/Stations/CombinedFurnitureStations2Tile.png` | 1009 | `Magic storage rework/mod-skeleton/Assets/original/Stations/CombinedFurnitureStations2Tile.png` | Station content; di luar 5 komponen inti, tapi berpotensi dependency crafting. Jangan integrasi tanpa keputusan scope. |
| Crafting Unit dependency (station tile/item) - REVIEW scope | REVIEW / perlu keputusan | `Magic storage source code/original/Stations/CombinedStations1Item.png` | 388 | `Magic storage rework/mod-skeleton/Assets/original/Stations/CombinedStations1Item.png` | Station content; di luar 5 komponen inti, tapi berpotensi dependency crafting. Jangan integrasi tanpa keputusan scope. |
| Crafting Unit dependency (station tile/item) - REVIEW scope | REVIEW / perlu keputusan | `Magic storage source code/original/Stations/CombinedStations1Tile.png` | 749 | `Magic storage rework/mod-skeleton/Assets/original/Stations/CombinedStations1Tile.png` | Station content; di luar 5 komponen inti, tapi berpotensi dependency crafting. Jangan integrasi tanpa keputusan scope. |
| Crafting Unit dependency (station tile/item) - REVIEW scope | REVIEW / perlu keputusan | `Magic storage source code/original/Stations/CombinedStations2Item.png` | 552 | `Magic storage rework/mod-skeleton/Assets/original/Stations/CombinedStations2Item.png` | Station content; di luar 5 komponen inti, tapi berpotensi dependency crafting. Jangan integrasi tanpa keputusan scope. |
| Crafting Unit dependency (station tile/item) - REVIEW scope | REVIEW / perlu keputusan | `Magic storage source code/original/Stations/CombinedStations2Tile.png` | 1044 | `Magic storage rework/mod-skeleton/Assets/original/Stations/CombinedStations2Tile.png` | Station content; di luar 5 komponen inti, tapi berpotensi dependency crafting. Jangan integrasi tanpa keputusan scope. |
| Crafting Unit dependency (station tile/item) - REVIEW scope | REVIEW / perlu keputusan | `Magic storage source code/original/Stations/CombinedStations3Item.png` | 543 | `Magic storage rework/mod-skeleton/Assets/original/Stations/CombinedStations3Item.png` | Station content; di luar 5 komponen inti, tapi berpotensi dependency crafting. Jangan integrasi tanpa keputusan scope. |
| Crafting Unit dependency (station tile/item) - REVIEW scope | REVIEW / perlu keputusan | `Magic storage source code/original/Stations/CombinedStations3Tile.png` | 1031 | `Magic storage rework/mod-skeleton/Assets/original/Stations/CombinedStations3Tile.png` | Station content; di luar 5 komponen inti, tapi berpotensi dependency crafting. Jangan integrasi tanpa keputusan scope. |
| Crafting Unit dependency (station tile/item) - REVIEW scope | REVIEW / perlu keputusan | `Magic storage source code/original/Stations/CombinedStations4Item.png` | 388 | `Magic storage rework/mod-skeleton/Assets/original/Stations/CombinedStations4Item.png` | Station content; di luar 5 komponen inti, tapi berpotensi dependency crafting. Jangan integrasi tanpa keputusan scope. |
| Crafting Unit dependency (station tile/item) - REVIEW scope | REVIEW / perlu keputusan | `Magic storage source code/original/Stations/CombinedStations4Tile.png` | 739 | `Magic storage rework/mod-skeleton/Assets/original/Stations/CombinedStations4Tile.png` | Station content; di luar 5 komponen inti, tapi berpotensi dependency crafting. Jangan integrasi tanpa keputusan scope. |
| Crafting Unit dependency (station tile/item) - REVIEW scope | REVIEW / perlu keputusan | `Magic storage source code/original/Stations/CrimsonAltar.png` | 434 | `Magic storage rework/mod-skeleton/Assets/original/Stations/CrimsonAltar.png` | Station content; di luar 5 komponen inti, tapi berpotensi dependency crafting. Jangan integrasi tanpa keputusan scope. |
| Crafting Unit dependency (station tile/item) - REVIEW scope | REVIEW / perlu keputusan | `Magic storage source code/original/Stations/DemonAltar.png` | 455 | `Magic storage rework/mod-skeleton/Assets/original/Stations/DemonAltar.png` | Station content; di luar 5 komponen inti, tapi berpotensi dependency crafting. Jangan integrasi tanpa keputusan scope. |
| EXCLUDE (Portable Crafting Access, out-of-scope) | EXCLUDE (luar scope) | `Magic storage source code/original/Items/PortableCraftingAccess.png` | 378 | `Magic storage rework/mod-skeleton/Assets/original/Items/PortableCraftingAccess.png` | Portable Crafting Access = out-of-scope. |
| EXCLUDE (Portable Crafting Access, out-of-scope) | EXCLUDE (luar scope) | `Magic storage source code/original/Items/PortableCraftingAccessHM.png` | 402 | `Magic storage rework/mod-skeleton/Assets/original/Items/PortableCraftingAccessHM.png` | Portable Crafting Access = out-of-scope. |
| EXCLUDE (Portable Crafting Access, out-of-scope) | EXCLUDE (luar scope) | `Magic storage source code/original/Items/PortableCraftingAccessPreHM.png` | 380 | `Magic storage rework/mod-skeleton/Assets/original/Items/PortableCraftingAccessPreHM.png` | Portable Crafting Access = out-of-scope. |
| EXCLUDE/REVIEW (tool/material, bukan 5 komponen inti) | EXCLUDE (luar scope) | `Magic storage source code/original/Items/RadiantJewel.png` | 214 | `Magic storage rework/mod-skeleton/Assets/original/Items/RadiantJewel.png` | Tool/material bukan 5 komponen inti; review kebutuhan. |
| EXCLUDE/REVIEW (tool/material, bukan 5 komponen inti) | EXCLUDE (luar scope) | `Magic storage source code/original/Items/ShadowDiamond.png` | 197 | `Magic storage rework/mod-skeleton/Assets/original/Items/ShadowDiamond.png` | Tool/material bukan 5 komponen inti; review kebutuhan. |
| EXCLUDE/REVIEW (tool/material, bukan 5 komponen inti) | EXCLUDE (luar scope) | `Magic storage source code/original/Items/StorageDeactivator.png` | 529 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageDeactivator.png` | Tool/material bukan 5 komponen inti; review kebutuhan. |
| EXCLUDE/REVIEW (tool/material, bukan 5 komponen inti) | EXCLUDE (luar scope) | `Magic storage source code/original/Items/StorageExtractor.png` | 274 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageExtractor.png` | Tool/material bukan 5 komponen inti; review kebutuhan. |
| Localization (semua komponen) | Siap pakai (dengan review penempatan) | `Magic storage source code/original/Localization/en-US.hjson` | 60373 | `Magic storage rework/mod-skeleton/Assets/original/Localization/en-US.hjson` | Localization; cek key yang dipakai komponen MSR saja. |
| Localization (semua komponen) | Siap pakai (dengan review penempatan) | `Magic storage source code/original/Localization/es-ES.hjson` | 67023 | `Magic storage rework/mod-skeleton/Assets/original/Localization/es-ES.hjson` | Localization; cek key yang dipakai komponen MSR saja. |
| Localization (semua komponen) | Siap pakai (dengan review penempatan) | `Magic storage source code/original/Localization/fr-FR.hjson` | 62592 | `Magic storage rework/mod-skeleton/Assets/original/Localization/fr-FR.hjson` | Localization; cek key yang dipakai komponen MSR saja. |
| Localization (semua komponen) | Siap pakai (dengan review penempatan) | `Magic storage source code/original/Localization/pl-PL.hjson` | 62777 | `Magic storage rework/mod-skeleton/Assets/original/Localization/pl-PL.hjson` | Localization; cek key yang dipakai komponen MSR saja. |
| Localization (semua komponen) | Siap pakai (dengan review penempatan) | `Magic storage source code/original/Localization/pt-BR.hjson` | 66664 | `Magic storage rework/mod-skeleton/Assets/original/Localization/pt-BR.hjson` | Localization; cek key yang dipakai komponen MSR saja. |
| Localization (semua komponen) | Siap pakai (dengan review penempatan) | `Magic storage source code/original/Localization/ru-RU.hjson` | 93277 | `Magic storage rework/mod-skeleton/Assets/original/Localization/ru-RU.hjson` | Localization; cek key yang dipakai komponen MSR saja. |
| Localization (semua komponen) | Siap pakai (dengan review penempatan) | `Magic storage source code/original/Localization/zh-Hans.hjson` | 59932 | `Magic storage rework/mod-skeleton/Assets/original/Localization/zh-Hans.hjson` | Localization; cek key yang dipakai komponen MSR saja. |
| Metadata (bukan aset runtime) | Siap pakai (dengan review penempatan) | `Magic storage source code/original/Properties/launchSettings.json` | 403 | `Magic storage rework/mod-skeleton/Assets/original/Properties/launchSettings.json` | Metadata proyek/source, bukan runtime asset mod. |
| Metadata (bukan aset runtime) | Siap pakai (dengan review penempatan) | `Magic storage source code/original/info.json` | 2594 | `Magic storage rework/mod-skeleton/Assets/original/info.json` | Metadata proyek/source, bukan runtime asset mod. |
| Metadata (bukan aset runtime) | Siap pakai (dengan review penempatan) | `Magic storage source code/original/workshop.json` | 112 | `Magic storage rework/mod-skeleton/Assets/original/workshop.json` | Metadata proyek/source, bukan runtime asset mod. |
| Mod icon (umum) | Siap pakai (dengan review penempatan) | `Magic storage source code/original/icon.png` | 4617 | `Magic storage rework/mod-skeleton/Assets/original/icon.png` |  |
| Mod icon (umum) | Siap pakai (dengan review penempatan) | `Magic storage source code/original/icon_workshop.png` | 1199 | `Magic storage rework/mod-skeleton/Assets/original/icon_workshop.png` |  |
| REVIEW (UI umum/config/debug) | REVIEW / perlu keputusan | `Magic storage source code/original/Assets/Config.png` | 219 | `Magic storage rework/mod-skeleton/Assets/original/Assets/Config.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| REVIEW (UI umum/config/debug) | REVIEW / perlu keputusan | `Magic storage source code/original/Assets/ConfigNetwork.png` | 209 | `Magic storage rework/mod-skeleton/Assets/original/Assets/ConfigNetwork.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| REVIEW (UI umum/config/debug) | REVIEW / perlu keputusan | `Magic storage source code/original/Assets/DebugPixels.png` | 76 | `Magic storage rework/mod-skeleton/Assets/original/Assets/DebugPixels.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| REVIEW (UI umum/config/debug) | REVIEW / perlu keputusan | `Magic storage source code/original/Assets/Resize.png` | 124 | `Magic storage rework/mod-skeleton/Assets/original/Assets/Resize.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageAccess.png` | 408 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageAccess.png` |  |
| Storage Access (tile) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Components/StorageAccess.png` | 450 | `Magic storage rework/mod-skeleton/Assets/original/Components/StorageAccess.png` | Texture tile 2x2/1x1; perlu verifikasi cara load texture tile di BunnyLoader. |
| Storage Access (tile) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Components/StorageAccess_Glow.png` | 246 | `Magic storage rework/mod-skeleton/Assets/original/Components/StorageAccess_Glow.png` | Texture tile 2x2/1x1; perlu verifikasi cara load texture tile di BunnyLoader. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterAll.png` | 179 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterAll.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterAmmo.png` | 145 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterAmmo.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterAmorAndEquips.png` | 326 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterAmorAndEquips.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterArmor.png` | 265 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterArmor.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterAxe.png` | 251 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterAxe.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterEquips.png` | 271 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterEquips.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterFishing.png` | 236 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterFishing.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterFullyResearched.png` | 321 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterFullyResearched.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterHammer.png` | 233 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterHammer.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterMagic.png` | 295 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterMagic.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterMaterials.png` | 215 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterMaterials.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterMelee.png` | 249 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterMelee.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterMisc.png` | 242 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterMisc.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterMiscGameplay.png` | 430 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterMiscGameplay.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterNotFullyResearched.png` | 308 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterNotFullyResearched.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterOtherWeapon.png` | 274 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterOtherWeapon.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterPickaxe.png` | 245 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterPickaxe.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterPotion.png` | 264 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterPotion.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterRanged.png` | 161 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterRanged.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterStackables.png` | 296 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterStackables.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterSummon.png` | 245 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterSummon.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterThrowing.png` | 177 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterThrowing.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterTile.png` | 155 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterTile.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterUnstackables.png` | 308 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterUnstackables.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/FilterVanity.png` | 298 | `Magic storage rework/mod-skeleton/Assets/original/Assets/FilterVanity.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/RecipeAll.png` | 136 | `Magic storage rework/mod-skeleton/Assets/original/Assets/RecipeAll.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/RecipeAvailable.png` | 123 | `Magic storage rework/mod-skeleton/Assets/original/Assets/RecipeAvailable.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/RecipeHistory.png` | 417 | `Magic storage rework/mod-skeleton/Assets/original/Assets/RecipeHistory.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/SearchBar.png` | 90 | `Magic storage rework/mod-skeleton/Assets/original/Assets/SearchBar.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/SortButtonBackground.png` | 223 | `Magic storage rework/mod-skeleton/Assets/original/Assets/SortButtonBackground.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/SortButtonBackgroundActive.png` | 230 | `Magic storage rework/mod-skeleton/Assets/original/Assets/SortButtonBackgroundActive.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/SortButtonBackgroundGeneralActive.png` | 231 | `Magic storage rework/mod-skeleton/Assets/original/Assets/SortButtonBackgroundGeneralActive.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/SortID.png` | 227 | `Magic storage rework/mod-skeleton/Assets/original/Assets/SortID.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/SortName.png` | 289 | `Magic storage rework/mod-skeleton/Assets/original/Assets/SortName.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/SortNumber.png` | 317 | `Magic storage rework/mod-skeleton/Assets/original/Assets/SortNumber.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Access/Crafting Unit (UI) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Assets/SortValue.png` | 170 | `Magic storage rework/mod-skeleton/Assets/original/Assets/SortValue.png` | UI texture; butuh verifikasi pipeline UI/asset BunnyLoader dan path referensi kode. |
| Storage Heart (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageHeart.png` | 408 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageHeart.png` |  |
| Storage Heart (tile) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Components/StorageHeart.png` | 456 | `Magic storage rework/mod-skeleton/Assets/original/Components/StorageHeart.png` | Texture tile 2x2/1x1; perlu verifikasi cara load texture tile di BunnyLoader. |
| Storage Heart (tile) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Components/StorageHeart_Glow.png` | 251 | `Magic storage rework/mod-skeleton/Assets/original/Components/StorageHeart_Glow.png` | Texture tile 2x2/1x1; perlu verifikasi cara load texture tile di BunnyLoader. |
| Storage Unit (item/foundation) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageUnit.png` | 404 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageUnit.png` |  |
| Storage Unit (item/foundation) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageUnitBlueChlorophyte.png` | 448 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageUnitBlueChlorophyte.png` |  |
| Storage Unit (item/foundation) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageUnitCrimtane.png` | 454 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageUnitCrimtane.png` |  |
| Storage Unit (item/foundation) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageUnitDemonite.png` | 452 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageUnitDemonite.png` |  |
| Storage Unit (item/foundation) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageUnitEmpty.png` | 362 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageUnitEmpty.png` |  |
| Storage Unit (item/foundation) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageUnitHallowed.png` | 458 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageUnitHallowed.png` |  |
| Storage Unit (item/foundation) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageUnitHellstone.png` | 457 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageUnitHellstone.png` |  |
| Storage Unit (item/foundation) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageUnitLuminite.png` | 472 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageUnitLuminite.png` |  |
| Storage Unit (item/foundation) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageUnitTerra.png` | 469 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageUnitTerra.png` |  |
| Storage Unit (item/foundation) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageUnitTiny.png` | 406 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageUnitTiny.png` |  |
| Storage Unit (tile/foundation) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Components/StorageUnit.png` | 5731 | `Magic storage rework/mod-skeleton/Assets/original/Components/StorageUnit.png` | Sheet 216x360 RGBA; dependency frame/anim tile unit (tier/fill/active) harus dipetakan sebelum dipakai. |
| Storage Unit (tile/foundation) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Components/StorageUnit_Glow.png` | 2022 | `Magic storage rework/mod-skeleton/Assets/original/Components/StorageUnit_Glow.png` | Texture tile 2x2/1x1; perlu verifikasi cara load texture tile di BunnyLoader. |
| Storage Upgrade (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/UpgradeBlueChlorophyte.png` | 185 | `Magic storage rework/mod-skeleton/Assets/original/Items/UpgradeBlueChlorophyte.png` | Aset item upgrade; perlu dicocokkan dengan tier/progression original. |
| Storage Upgrade (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/UpgradeCrimtane.png` | 188 | `Magic storage rework/mod-skeleton/Assets/original/Items/UpgradeCrimtane.png` | Aset item upgrade; perlu dicocokkan dengan tier/progression original. |
| Storage Upgrade (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/UpgradeDemonite.png` | 189 | `Magic storage rework/mod-skeleton/Assets/original/Items/UpgradeDemonite.png` | Aset item upgrade; perlu dicocokkan dengan tier/progression original. |
| Storage Upgrade (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/UpgradeHallowed.png` | 189 | `Magic storage rework/mod-skeleton/Assets/original/Items/UpgradeHallowed.png` | Aset item upgrade; perlu dicocokkan dengan tier/progression original. |
| Storage Upgrade (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/UpgradeHellstone.png` | 189 | `Magic storage rework/mod-skeleton/Assets/original/Items/UpgradeHellstone.png` | Aset item upgrade; perlu dicocokkan dengan tier/progression original. |
| Storage Upgrade (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/UpgradeLuminite.png` | 186 | `Magic storage rework/mod-skeleton/Assets/original/Items/UpgradeLuminite.png` | Aset item upgrade; perlu dicocokkan dengan tier/progression original. |
| Storage Upgrade (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/UpgradeTerra.png` | 208 | `Magic storage rework/mod-skeleton/Assets/original/Items/UpgradeTerra.png` | Aset item upgrade; perlu dicocokkan dengan tier/progression original. |
| Storage Upgrade/Core material (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageCore.png` | 174 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageCore.png` | Material/core; terkait upgrade/progression, bukan salah satu 5 komponen tile utama. |
| Storage Upgrade/Core material (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageCoreBlueChlorophyte.png` | 195 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageCoreBlueChlorophyte.png` | Material/core; terkait upgrade/progression, bukan salah satu 5 komponen tile utama. |
| Storage Upgrade/Core material (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageCoreCrimtane.png` | 195 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageCoreCrimtane.png` | Material/core; terkait upgrade/progression, bukan salah satu 5 komponen tile utama. |
| Storage Upgrade/Core material (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageCoreDemonite.png` | 195 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageCoreDemonite.png` | Material/core; terkait upgrade/progression, bukan salah satu 5 komponen tile utama. |
| Storage Upgrade/Core material (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageCoreHallowed.png` | 197 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageCoreHallowed.png` | Material/core; terkait upgrade/progression, bukan salah satu 5 komponen tile utama. |
| Storage Upgrade/Core material (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageCoreHellstone.png` | 191 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageCoreHellstone.png` | Material/core; terkait upgrade/progression, bukan salah satu 5 komponen tile utama. |
| Storage Upgrade/Core material (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageCoreLuminite.png` | 197 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageCoreLuminite.png` | Material/core; terkait upgrade/progression, bukan salah satu 5 komponen tile utama. |
| Storage Upgrade/Core material (item) | Siap sebagai referensi aset; perlu adaptasi path/loading BunnyLoader | `Magic storage source code/original/Items/StorageCoreTerra.png` | 198 | `Magic storage rework/mod-skeleton/Assets/original/Items/StorageCoreTerra.png` | Material/core; terkait upgrade/progression, bukan salah satu 5 komponen tile utama. |

## Dependensi aset / referensi kode
- **Tile 2x2 (Heart/Access/Crafting/Unit):** texture component di `Components/*.png` dipakai oleh tile terkait; frame/origin tile harus cocok dengan `TileObjectData.Style2x2`/framing. `StorageUnit.png` adalah sheet besar (216x360) -> butuh mapping frame tier/fill/active yang akurat.
- **Connector/Component base:** `StorageConnector.png` (72x72) dan `StorageComponent*.png` kemungkinan dipakai untuk variasi koneksi/frame; perlu verifikasi kode original (`Components/StorageConnector.cs`, `StorageComponent.cs`) sebelum integrasi.
- **Item icons:** `Items/*.png` biasanya dipasangkan dengan class item bernama sama di tModLoader; di BunnyLoader path/naming loader harus diverifikasi.
- **UI assets (`Assets/*.png`):** direferensikan oleh UI original (sorting/filtering/search/recipe). Perlu audit referensi string/path di source original sebelum dipakai.
- **Localization (`Localization/*.hjson`):** key harus cocok dengan nama mod/item/tile/UI yang dipakai MSR; jangan copy semua key tanpa penyesuaian namespace/id.

## Kompatibilitas format (belum terverifikasi runtime)
- Semua aset gambar yang ditemukan berformat PNG (RGBA pada sampel). Ini **SOURCE VERIFIED** secara file format.
- Kompatibilitas loader BunnyLoader untuk path/nama/spritesheet/frame/anim: **NOT VERIFIED** (belum ada bukti runtime/build di BL).
- Struktur folder tModLoader-style (`Items/`, `Components/`, `Assets/`, `Localization/`) belum tentu sama dengan konvensi runtime BunnyLoader untuk mod ini: **NEEDS RUNTIME/BUILD TEST**.
- JSON (`info.json`, `workshop.json`, `Properties/launchSettings.json`) adalah metadata source/workshop, bukan aset runtime mod BunnyLoader.

## Aset yang harus dikecualikan (scope)
- `Items/PortableCraftingAccess*.png` (3 file): Portable Crafting Access / out-of-scope.
- `Items/StorageDeactivator.png`, `Items/StorageExtractor.png`, `Items/RadiantJewel.png`, `Items/ShadowDiamond.png`: tool/material bukan 5 komponen inti (review; default exclude dari implementasi MSR).
- `Stations/*` (14 file): konten station/altar tambahan; berpotensi terkait crafting tetapi di luar 5 komponen inti. Tandai REVIEW, jangan integrasi otomatis.
- `Assets/Config*.png`, `Assets/DebugPixels.png`, `Assets/Resize.png`: UI umum/debug/config; bukan komponen inti (review).

## Rekomendasi sebelum integrasi
1. Integrasi hanya aset untuk 5 komponen + Storage Unit fondasi + localization minimal yang dipakai.
2. Buat mapping manual frame `StorageUnit.png` (216x360) dan `StorageConnector.png` (72x72) dari source original.
3. Verifikasi konvensi load aset BunnyLoader (path, nama class->texture, spritesheet tile) dengan spike build/runtime kecil.
4. Jangan copy `PortableCraftingAccess`, tool/material non-scope, station content, atau config/debug UI ke mod-skeleton tanpa keputusan eksplisit.
5. Setelah integrasi, audit ulang referensi path di kode C# MSR terhadap lokasi aset aktual.

## Validasi audit
- Semua 114 aset png/hjson/json di `Magic storage source code/original/` tercatat dalam tabel di atas.
- Tidak ada perubahan pada `Magic storage source code/original/`, `Magic storage source code/admin-reference/`, atau `Magic storage rework/mod-skeleton/`.
