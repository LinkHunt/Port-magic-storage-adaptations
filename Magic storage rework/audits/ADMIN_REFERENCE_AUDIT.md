# ADMIN_REFERENCE_AUDIT.md

Tanggal audit: 2026-12-16 (statis)  
Sumber: `/storage/emulated/0/Download/magicstorage.bl` (ZIP, 167 entries, tidak diubah).  
Metode: list seluruh 167 entry arsip + inspeksi file kunci dari ekstrak sementara `/data/local/tmp/opencode/bl_extract` (read-only). **Tidak ada runtime test.**

## Cakupan inspeksi
- Seluruh entry arsip diperiksa (167). File yang dipilih untuk referensi MSR: 32 file (lihat `SELECTED_FILES.txt`).
- Yang tidak dipilih (tetap diaudit keberadaannya): RemoteAccess/Portable/Locator (`StorageLocators.cs`, `PortableAccess*.png`, dll), Automaton NPC, drops non-scope, station/altar/furniture tambahan, config files, UI textures non-esensial, bin (`UnifiedStorage.dll`), banner/icon/license/changelog duplikatif.

## Ringkasan
Admin mod (\"Magic Storage Adaptation\", package `UnifiedStorage`, manifest blVersion 3) berguna sebagai referensi pola implementasi BunnyLoader. **Tidak layak jadi basis final mentah** untuk MSR karena persistensi item tidak lengkap dan scope melebar.

## Audit per komponen

| Komponen | File/path aktual (admin) | Fungsi implementasi | API/pola BunnyLoader yang dipakai | Kelebihan | Kekurangan / risiko | Beda vs original Magic Storage | Layak jadi referensi MSR? |
|---|---|---|---|---|---|---|---|
| Item storage / persistence | `Common/Storage/ItemStore.cs` | Simpan slot item (insert/extract/compact/count/room), save/load list TagCompound | `Terraria.ModLoader.IO.TagCompound` (`ToSave`/`LoadSave`/`GetInt/GetString`) | Sederhana, mudah dibaca | **KRITIS:** hanya `Type,Prefix,Stack,Id`; tidak simpan ModItem/GlobalItem/custom data. `SetCapacity` saat load bisa menaikkan kapasitas ke jumlah slot. | Original memakai `ItemIO.Save` + `Utility.SafelyLoadItem` dan menyimpan data item penuh. | **Sebatas pola struktur saja. BUKAN format final.** |
| Network scan | `Common/Storage/NetworkScan.cs` | Flood-fill 4-neighbor atas tile storage; summarize owner/heart count | API tile/posisi biasa; delegate `kindAt/ownerAt` | Jelas, validasi 1-heart | Limit hardcoded 6000; scan on-demand; perlu cek parity original untuk edge case. | Original pakai graph component/link (`TEStorageComponent` network). | Ya, referensi starting point + risiko. |
| Network access/resolve | `Common/Game/NetworkAccess.cs` | Resolve tile posisi -> heart/units/group akses | `TileObjectData`, `TileEntity.ByPosition`, `ModContent.GetInstance<T>()` | Pola BunnyLoader konkret | Perlu cek runtime; asumsi origin tile entity. | Original resolve via TEStorageCenter/component graph. | Ya, referensi. |
| Storage defs/tier | `Common/Storage/StorageDefs.cs` | Konstanta tier/slot/upgrade | - | Ringkas | Perlu verifikasi 1:1 dengan original. | Original punya config/tier sendiri. | Referensi, wajib cross-check. |
| Transfer/deposit/withdraw | `Common/Storage/Transfer.cs` | Deposit/withdraw/quick stack, top-up/add new, rollback dasar | Item vanilla API | Ada rollback dasar | Belum terbukti atomic end-to-end; perlu test dup/loss. | Original flow lebih kompleks + UI states. | Ya, referensi alur. |
| Crafting/recipes | `Common/Storage/Recipes.cs`, `Common/Storage/Catalog.cs` | Evaluasi recipe/pool/available items | Recipe/Main recipe arrays | Cukup untuk adaptasi sederhana | Bukan parity penuh recipe pipeline original; scope bisa drift. | Original terintegrasi dengan MagicStorage recipe/crafting GUI kompleks. | Referensi terbatas. |
| TileEntities | `Content/TileEntities/StorageEntities.cs` | `StorageUnitEntity`/`StorageHeartEntity` SaveData/LoadData/NetSend/NetReceive/Update | `ModTileEntity.SaveData/LoadData/NetSend/NetReceive/IsTileValidForEntity`, `NetMessage.SendData` | Bukti pola TE BunnyLoader nyata | Unit simpan item via ItemStore (tidak penuh). Heart simpan stations/graves/lostStations; ada asumsi sync. Runtime UNTESTED. | Original TE simpan item penuh + metadata lebih kaya. | Ya untuk pola TE; **tidak** untuk format item. |
| Tiles/blocks | `Content/Tiles/StorageTiles.cs`, `Content/Items/StorageBlocks.cs` | Tile behavior, open UI, placement, kill guard saat berisi | `ModTile`, `ModItem`, `TileObjectData` | Ada guard `CanKillTile` untuk unit berisi | Mengandung RemoteAccess/Environment hooks out-of-scope. | Original punya komponen tile lebih lengkap. | Referensi selektif. |
| Upgrades | `Content/Items/StorageUpgrades.cs`, `Common/Storage/StorageDefs.cs` | Definisi upgrade tier | `ModItem` | Sederhana | Harus diverifikasi 1:1 dengan original (jenis/efek/progression). | Original punya upgrade set/behavior tertentu. | Referensi awal. |
| UI | `Common/UI/StorageUIState*.cs`, `Common/Systems/StorageSystem.cs`, `Common/UI/UiScale.cs` | UI state, layout, edit, net, session, input region manual | `UIState`, `UIElement`, `GUIInputRegionManager.RegisterInputRegion` (dipakai), `UserInterface` | Menunjukkan pola mobile input region manual | Kompleks/buggy (konteks proyek); `UiScale` helper internal; API input region tidak terdok di API ref lokal; raw copy berisiko. | Original UI jauh lebih fitur-lengkap tapi berbasis tModLoader. | **Jangan salin mentah.** Referensi teknis terbatas. |
| Net/multiplayer | `Common/Net/*`, `Common/Systems/StorageNetSystem.cs` | Packet/snapshot/sync client-server | `Mod.HandlePacket`/net send/receive | Ada contoh wire format | MSR single-player scope; kompleks. | Original netcode tModLoader berbeda. | Tidak untuk implementasi MSR sekarang. |
| Mod entry | `magicstorage.cs`, `manifest.json` | Entry mod/load | `Mod`/manifest BunnyLoader | Konfirmasi target BunnyLoader | - | Berbeda struktur dari original tModLoader mod. | Referensi metadata saja. |

## Temuan penting
1. **Persistensi item tidak lengkap (KRITIS):** `ItemStore`/jalur save admin hanya ID/prefix/stack. Tidak memenuhi syarat ModItem/GlobalItem/custom data.
2. **Phase 0 menetapkan dasar yang benar:** gunakan `ItemIO.Save/Load` (verified di source BunnyLoader, runtime UNTESTED).
3. **TileEntity BunnyLoader ada pola nyata:** `SaveData/LoadData/NetSend/NetReceive/IsTileValidForEntity` dipakai; tapi runtime belum diuji.
4. **UI mobile ada pola, bukan bukti final:** `GUIInputRegionManager.RegisterInputRegion` dipakai, tapi deklarasi tidak ada di API ref lokal; helper `UiScale` internal admin.
5. **Scope creep:** admin mengandung Remote/Portable/Locator, Environment, Automaton NPC, stations tambahan, net multiplayer.
6. **Risiko duplikasi/loss:** perlu desain transaksi/rollback dan test withdraw/deposit/save-load.

## Keputusan untuk MSR
- Gunakan admin sebagai referensi: NetworkScan/NetworkAccess, pola TileEntity/tile, guard break, alur Transfer.
- Tolak untuk final MSR: format ItemStore, netcode multiplayer, remote/environment/NPC, UI mentah, helper internal sebagai "API resmi".
