# ADMIN_REFERENCE_AUDIT.md

Tanggal: 2026-12-16 (statis, dari ekstrak `magicstorage.bl`)  
Sumber: `/storage/emulated/0/Download/magicstorage.bl` (tidak diubah). Ekstrak sementara: `/data/local/tmp/opencode/bl_extract`.

## Ringkasan
Admin mod ("Magic Storage Adaptation", UnifiedStorage, manifest blVersion 3) berguna sebagai referensi implementasi BunnyLoader, tetapi **tidak boleh dipakai sebagai basis final mentah** untuk MSR karena scope melebar dan persistensi item tidak lengkap.

## Tabel audit

| Komponen | File admin | Kegunaan | Kekurangan / risiko | Keputusan MSR |
|---|---|---|---|---|
| Item storage | `Common/Storage/ItemStore.cs` | Pola store/insert/extract/compact sederhana | Hanya `Type,Prefix,Stack,Id`; tidak simpan ModItem/GlobalItem/custom data. `LoadSave` menaikkan kapasitas ke jumlah slot saat load. | **JANGAN** pakai format final. Pakai sebagai referensi struktur saja; format final pakai `ItemIO.Save/Load`. |
| Network scan | `Common/Storage/NetworkScan.cs` | Flood-fill 4-neighbor, limit, summarize owner/heart count | Limit hardcoded 6000; tidak ada rebuild graph event-driven; perlu cek parity original. | Pakai sebagai starting point, audit edge case. |
| Network resolve | `Common/Game/NetworkAccess.cs` | Resolve tile -> heart/units/group | Bergantung TileObjectData/TE lookup; perlu cek behavior BunnyLoader runtime. | Pakai sebagai starting point. |
| Defs/tier | `Common/Storage/StorageDefs.cs` | Tier/upgrade table ringkas | Perlu verifikasi 1:1 dengan original. | Referensi, wajib cross-check ke original. |
| Transfer | `Common/Storage/Transfer.cs` | Deposit/withdraw/quick stack/pools + rollback dasar | Belum terbukti atomic end-to-end; perlu test dup/loss. | Referensi baik; perlu test keras. |
| Crafting logic | `Common/Storage/Recipes.cs`, `Catalog.cs` | Evaluasi recipe/pool | Bukan pipeline recipe tModLoader original; parity belum terbukti. | Referensi saja; perlu desain MSR yang sesuai original scope. |
| TileEntities | `Content/TileEntities/StorageEntities.cs` | Contoh `ModTileEntity.SaveData/LoadData/NetSend/NetReceive` di BunnyLoader | Simpan item via ItemStore (tidak penuh). Heart simpan stations/graves; ada RemoteAccessEntity (out of scope). | Ambil pola TE, ganti format item. |
| Tiles | `Content/Tiles/StorageTiles.cs` | Pola tile/UI open/upgrade/guard break saat berisi | Mengandung RemoteAccess/Environment hooks di luar scope. | Ambil pola relevan saja. |
| UI | `Common/UI/*`, `Common/Systems/StorageSystem.cs` | Contoh UI mobile, `GUIInputRegionManager` manual, native keyboard flow | Disebut buggy (owner); kompleks; beberapa API tidak ada di API reference lokal. | Jangan salin mentah. Pakai sebagai referensi teknis. |
| Net | `Common/Net/*` | Contoh HandlePacket/snapshot | Multiplayer/out-of-scope untuk MSR; kompleks. | Jangan pakai. |

## Temuan utama
1. **Persistensi tidak lengkap (KRITIS):** ItemStore/NetItems hanya ID/prefix/stack. Tidak memenuhi syarat ModItem/GlobalItem/custom data.
2. **Scope melebar:** admin berisi RemoteAccess, Locator, PortableAccess, Environment, Automaton/NPC, stations ekstra.
3. **UI mobile ada pola berguna tapi belum resmi/terbukti:** `GUIInputRegionManager.RegisterInputRegion` dipakai, tapi deklarasi tidak ada di API reference lokal; runtime belum diuji.
4. **Network scan sederhana:** bagus untuk audit, tapi perlu verifikasi kasus place/break/load/no-heart/multi-heart.
5. **TileEntity hook ada:** pola SaveData/LoadData/IsTileValidForEntity sesuai BunnyLoader source, tapi runtime save/load tetap UNTESTED.

## Keputusan
- Pakai admin sebagai referensi implementasi BunnyLoader untuk: NetworkScan/NetworkAccess, pola TE, guard break unit berisi, alur Transfer.
- Tolak sebagai format final: ItemStore/NetItems persistence, netcode multiplayer, remote/environment/NPC features, UI mentah.
