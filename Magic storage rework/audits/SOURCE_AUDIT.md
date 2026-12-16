# SOURCE_AUDIT.md

Tanggal audit: 2026-12-16  
Status: audit statis (baca source). **Belum ada build/test in-game/save-load**.

## Scope audit (sesuai permintaan)
- Storage Heart dan Storage Unit.
- ItemStore serta mekanisme SaveData/LoadData.
- NetworkScan dan NetworkAccess.
- Crafting dan Storage Upgrade.
- UI original dan kompatibilitas API BunnyLoader.
- Bandingkan implementasi admin dengan source original.
- Identifikasi kode yang bisa digunakan, yang perlu diadaptasi, dan yang belum didukung API BunnyLoader.

## Sumber yang diaudit (bukti path)
1. Original Magic Storage (tModLoader): `/storage/emulated/0/Download/SteamWorkshop/Mods/Magic Storage/MagicStorage`
2. BunnyLoader admin implementation (`.bl`, format zip/OOXML): `/storage/emulated/0/Download/magicstorage.bl` (652196 bytes)

Catatan akses: kedua path ada dan bisa dibaca di environment ini (dicek dengan `ls`). Source **tidak diubah**.

---

## 1) Struktur kedua source

### 1.1 Original Magic Storage (ringkas)
Top-level (hasil `ls`): `Assets/`, `Common/`, `Components/`, `CrossMod/`, `CraftingGUI.cs`, `DecraftingGUI.cs`, `Edits/`, `Items/`, `Localization/`, `Modules/`, `NPCs/`, `UI/`, `MagicStorageMod.cs`, `MagicStorageConfig.cs`, `NetHelper.cs`, dll.
- Komponen tile/TE: `Components/StorageHeart.cs`, `TEStorageHeart.cs`, `StorageUnit.cs`, `TEStorageUnit.cs`, `TEAbstractStorageUnit.cs`, `StorageAccess.cs`, `TEStorageAccess.cs`, `StorageComponent.cs`, `TEStorageComponent.cs`, `TECraftingAccess.cs`, `StorageConnector.cs`, dll.
- Item/upgrade: `Items/Upgrades/Upgrade*.cs` (Demonite, Crimtane, Hellstone, Hallowed, BlueChlorophyte, Luminite, Terra) + item unit/komponen lain.
- Persistensi/IO: `Common/Utils/Utility.ItemIO.cs` (wrapper `ItemIO.Save/Load/Send/Receive`), `Common/Systems/StorageWorld.cs`.
- Network/sync: `Components/TEStorageComponent.cs` (SearchAndRefreshNetwork/Link), `NetHelper.cs` (besar).
- UI: `UI/` (banyak state), `CraftingGUI.cs`, `StorageGUI`-related (folder UI/States), plus config/UI systems.

### 1.2 Admin `.bl` (isi zip, 167 entries; namespace `UnifiedStorage`, manifest `magicstorage`, "Magic Storage Adaptation" v3.0.0, `blVersion: 3`)
Bagian relevan:
- `Common/Storage/ItemStore.cs` (storage slot/group)
- `Common/Storage/NetworkScan.cs` (flood fill)
- `Common/Game/NetworkAccess.cs` (resolve network)
- `Common/Storage/StorageDefs.cs` (tier/upgrade constants)
- `Common/Storage/Transfer.cs` (deposit/withdraw/quick stack/craft pools)
- `Common/Storage/Recipes.cs` (recipe eval/craft logic)
- `Common/Systems/StorageSystem.cs` (UI open/close/rescan lifecycle)
- `Common/Systems/StorageNetSystem.cs`, `Common/Net/*` (sync multiplayer)
- `Content/TileEntities/StorageEntities.cs` (StorageUnitEntity, StorageHeartEntity, RemoteAccessEntity)
- `Content/Tiles/StorageTiles.cs` (tile behavior: right click, upgrade, deactivator/core, kill rules)
- `Content/Items/StorageBlocks.cs`, `StorageUpgrades.cs`, `StorageUnitTools.cs`, `StorageLocators.cs`, `StorageEnvironment.cs`
- `Common/UI/*` (StorageUIState + parts, PngButton/IconGrid/EditOverlay)
- `magicstorage.cs` (`Mod.HandlePacket -> StorageNet.Receive`), `manifest.json`

Catatan scope: admin `.bl` juga berisi fitur di luar scope MSR (RemoteAccess, Locator/PortableAccess, Environment/Automaton/NPC/drops, stations tambahan). Ini harus **tidak** diadopsi mentah ke MSR.

---

## 2) Pemetaan class dan dependency (fokus area audit)

### 2.1 Original (tModLoader)
- `StorageComponent : ModTile` (`Components/StorageComponent.cs:8+`)
  - Hook tile entity via `GetTileEntity()`; fallback `TEStorageComponent.Hook_AfterPlacement_NoEntity`.
  - Kill: `KillMultiTile` memanggil `SearchAndRefreshNetwork` (`Components/StorageComponent.cs:100-130`).
- `TEStorageComponent : ModTileEntity` (`Components/TEStorageComponent.cs:11+`)
  - Punya `StorageCenter`, `Link/Unlink`, `SearchAndRefreshNetwork` (`:238-255`), `SaveData/LoadData` menyimpan center+network (`:261-272`), `NetSend/NetReceive` (`:252-260`).
- `TEAbstractStorageUnit : TEStorageComponent` (`Components/TEAbstractStorageUnit.cs:9+`)
  - State: `Inactive`, `center`; abstrak `GetItems/DepositItem/TryWithdraw/HasSpaceInStackFor`.
  - Save/Load center+inactive (`:33-68`).
- `TEStorageUnit : TEAbstractStorageUnit` (`Components/TEStorageUnit.cs:21+`)
  - Data aktual: `List<Item> items` + metadata hashset (`hasItem/hasSpaceInStack/hasItemNoPrefix`).
  - `SaveData` menyimpan `items.Select(ItemIO.Save)` (`:548-554`).
  - `LoadData` load via `Utility.SafelyLoadItem` dan rebuild metadata (`:555-575`).
  - `NetSend/NetReceive` pakai queue operasi (FullySync/Deposit/Withdraw/...) dan kompresi (`:577+`).
  - `DepositItem/TryWithdraw/WithdrawStack` menjaga metadata/frame/net-op (bagian lain file, diverifikasi sebagian lewat grep baris operasi).
- `TEStorageHeart : TEStorageCenter/TE` (`Components/TEStorageHeart.cs`, 1199 baris)
  - Operasi deposit/withdraw/compact + audit + client ops queue; `GetStoredItems()` aggregate dari storage units (`grep:167`).
  - Bergantung banyak sistem Magic Storage (audit, security, modules, crafting, net helper).
- `Utility.ItemIO` (`Common/Utils/Utility.ItemIO.cs:12+`)
  - Pakai `Terraria.ModLoader.IO.ItemIO.Save/Load/Send/Receive` dengan fallback aman (`SafelyLoadItem`, `SafelyReadItem`).
- `StorageWorld` (`Common/Systems/StorageWorld.cs`) menyimpan flag dunia (diamond/help tips/modded), bukan isi item unit.

### 2.2 Admin (BunnyLoader/UnifiedStorage)
- `ItemStore` (`Common/Storage/ItemStore.cs`)
  - Slot: `StoredSlot { Type, Prefix, Stack, Id }` (`:8-14`). **Tidak ada field data item lain**.
  - Operasi: `Count/Room/TopUp/AddNew/Insert/Extract/Compact/Entries` (`:35-165`).
  - Save: `ToSave` -> `TagCompound { i,p,s }` memakai `toId` (`:166-173`).
  - Load: `LoadSave` resolve `fromId`; item mod-unloaded disimpan sebagai `Type=-1, Id` (`:175-193`).
  - `StorageGroup` agregasi multi-store (`:197-256`).
- `NetworkScan` (`Common/Storage/NetworkScan.cs`)
  - Flood fill 4-neighbor atas tile storage (`Scan`, limit) (`:27-52`).
  - `Summarize` collapse cell ke owner top-left, valid kalau tepat 1 heart (`:55-76`).
- `NetworkAccess` (`Common/Game/NetworkAccess.cs`)
  - Map tile type -> `NetKind` (`Kinds()`), resolve jadi `ResolvedNetwork` (`Resolve`) dengan heart, units aktif, `StorageGroup` (`:44-112`).
  - `Connected()` untuk info kapasitas tanpa butuh heart data lengkap (`:114-124`).
- Tile entities (`Content/TileEntities/StorageEntities.cs`)
  - `StorageUnitEntity`: `Tier, Inactive, ItemStore Store`; `SaveData/LoadData` simpan tier/inactive/items (`:67-81`); `NetSend/NetReceive` hanya tier/inactive/UsedSlots (`:83-97`) + snapshot penuh lewat mekanisme net lain.
  - `StorageHeartEntity`: simpan station ids + grave ids, termasuk unloaded mod id (`:114-161`).
  - `RemoteAccessEntity`: simpan link heartX/Y (`:165-201`) (fitur di luar scope MSR).
- Tile behavior (`Content/Tiles/StorageTiles.cs`)
  - Heart right click: link tool / buka UI (`:72-90`).
  - Unit: blok break kalau ada isi (`:115-125`), upgrade by held item + `StorageDefs.UpgradeFor`, support remote client command (`:129-177`), core/deactivator via `UnitTools`.
  - Access/Crafting tile buka tab UI (`:206-219`, `:287-292`).
- `StorageSystem` (`Common/Systems/StorageSystem.cs`)
  - Buka UI, mode native chest / mod UI / remote client request session (`:145-220`).
  - Rescan: client minta refresh, server resolve `NetworkAccess.Resolve` (`:300-309`).
  - Banyak logic HUD/touch/keyboard guard (mobile-specific).
- Crafting (`Common/Storage/Recipes.cs`, `Common/Storage/Transfer.cs`)
  - `RecipeLogic` evaluasi bahan/station/condition, plan ingredient, `Craft` ambil dari `IPools` lalu `deliver` (`Recipes.cs:65-200`).
  - `Transfer.MakePools` ambil dari storage dulu lalu inventory; return item saat gagal/race (`Transfer.cs:116-196`).
  - `Recipes`/`Catalog`/`RecipeBook` (belum dibaca penuh) dipakai UI/net untuk daftar resep.
- Upgrade (`Common/Storage/StorageDefs.cs`, `Content/Items/StorageUpgrades.cs`, tile logic)
  - Definisi tier+upgrade statis (`StorageDefs.cs:20-52`).
  - Item upgrade + resep (`StorageUpgrades.cs`).

---
## 3) Perbandingan implementasi (admin vs original)

### 3.1 Storage Heart / Storage Unit

| Aspek | Original Magic Storage | Admin `.bl` | Dampak untuk MSR |
|---|---|---|---|
| Model data | TE-based (`TEStorageHeart`, `TEStorageUnit`, `TEAbstractStorageUnit`) dengan `List<Item>` nyata di unit | `ModTileEntity` (`StorageHeartEntity`, `StorageUnitEntity`) dengan `ItemStore` (slot ringkas) | Cocok untuk scope kecil, tapi representasi item jauh lebih sempit |
| Isi unit | `items` + metadata hashset; kapasitas dari tier tile (`TEStorageUnit.cs:73-120`) | `Store` kapasitas by tier (`StorageUnitEntity.cs:18-40`, `StorageDefs.SlotsForTier`) | Konsep kapasitas sama; angka/tier perlu dicocokkan ke original |
| Inactive unit | Ada (`Inactive`), dipakai di logic heart/unit | Ada (`Inactive`) dan diskip saat resolve network (`NetworkAccess.cs:100-102`) | Bisa dipakai, perlu verifikasi perilaku original saat inactive |
| Heart state | Kompleks: center/link, operasi client queue, audit, modules, remote/crafting/env | Simpan stations + graves saja (`StorageHeartEntity`) | Untuk MSR (tanpa env/remote modul penuh) lebih sederhana, tapi kehilangan banyak perilaku original |
| Destroy/kill | Kill tile entity + refresh network (`StorageComponent.cs:114-134`) | Unit blok hancur jika berisi (`StorageUnitTile.CanKillTile`); heart drop stations/graves (`KillMultiTile`) | Perlu dicocokkan ke perilaku original Heart/Unit (aturan destroy) sesuai spec |

### 3.2 ItemStore + SaveData/LoadData (KRITIS)

| Aspek | Original | Admin | Status vs requirement |
|---|---|---|---|
| Bentuk data item | Objek `Item` penuh | `StoredSlot {Type,Prefix,Stack,Id}` | **Gap besar** |
| Save item | `ItemIO.Save(item)` per item (`TEStorageUnit.SaveData`: `Components/TEStorageUnit.cs:548-554`) | `ToSave` simpan `{i,p,s}` saja (`ItemStore.cs:166-173`) | Admin tidak simpan data item penuh |
| Load item | `Utility.SafelyLoadItem` (`TEStorageUnit.LoadData`: `:555-575`) | `LoadSave` resolve id->type; unloaded mod jadi placeholder Type=-1 (`ItemStore.cs:175-193`) | Identity modded sebagian tertangani, tapi data custom tidak |
| ModItem/GlobalItem data | Ditangani oleh tModLoader `ItemIO` (bukti: wrapper `Utility.ItemIO.cs` pakai `ItemIO.Save/Load/Send/Receive`) | Tidak ada pemanggilan ItemIO/GlobalItem data; hanya id/prefix/stack | **Belum memenuhi requirement 3.2** |
| Prefix | Tersimpan (bagian Item / juga stack key) | Tersimpan (`Prefix`) | OK untuk prefix |
| Stack | Tersimpan | Tersimpan | OK |
| Favorit / state item lain | Ada di item penuh | Tidak ada | Tidak dibutuhkan eksplisit spec, tapi bukti keterbatasan format |

Temuan bukti: `Common/Net/NetItems.cs` admin juga hanya wire `Id,Prefix,Stack` (`WireStack` record, Write/Read). Jadi limitasi bukan hanya save, tapi juga model data/sync.

### 3.3 NetworkScan / NetworkAccess

| Aspek | Original | Admin | Catatan |
|---|---|---|---|
| Bentuk network | TE component graph + `StorageCenter/ComponentManager`, `SearchAndRefreshNetwork`, link/unlink, assignedNetwork | Flood-fill tile stateless (`NetworkScan.Scan`) + summarize owner + resolve TE (`NetworkAccess.Resolve`) | Admin lebih sederhana dan mudah diaudit |
| Trigger rebuild | On place/kill/search/refresh (`StorageComponent`, `TEStorageComponent`) | Tidak ada graph persisten; resolve on demand saat open/rescan/connected query (`StorageSystem.Rescan`) | Sederhana, tapi perlu cek semua kasus place/kill/load |
| Validasi heart | Original punya center/heart rules kompleks | Valid hanya jika tepat 1 heart (`NetworkScan.Summarize`) | Sesuai kebutuhan dasar MSR |
| Batas scan | Tidak sama persis (berbasis component graph) | Hard limit `MaxNetworkCells = 6000` (`StorageDefs.cs`) | Perlu cek kecukupan/risiko truncation |
| Remote access | Ada (RemoteAccess/Portable) | Ada juga di admin (RemoteAccessEntity/Tile), tapi **out of scope MSR** | Jangan dibawa ke MSR |

### 3.4 Crafting

| Aspek | Original | Admin | Catatan |
|---|---|---|---|
| Sistem resep | Integrasi penuh tModLoader recipe (`MagicCache/Recipes`, `CraftingGUI`, `Common/Systems/*`) | Sistem custom `RecipeLogic` + `Recipes`/`RecipeBook`/`Catalog`/UI sendiri | Admin bukan port 1:1 logic original; perlu verifikasi hasil craft sama |
| Sumber bahan | Dari network/storage heart + mekanik original | `Transfer.MakePools` ambil storage dulu lalu inventory (`Transfer.cs:116-166`) | Arah sesuai (storage+inventory) tapi perilaku detail perlu diuji |
| Konsumsi/rollback | Original punya alur operasi heart/net kompleks | `RecipeLogic.Craft` ambil bahan stepwise; kalau kurang di tengah, mengembalikan (`Recipes.cs:171-195`) | Ada rollback dasar; tetap perlu uji atomicity/edge case |
| Stasiun crafting | TE crafting access/environment di original | Heart menyimpan station ids (`StorageHeartEntity`), UI kirim station/grave info | Model beda; MSR perlu pastikan "crafting unit behavior" sesuai original scope |
| UI craft | `CraftingGUI.cs` + UI states original | `StorageUIState` crafting tab (`Common/UI/*`) | UI admin custom; spec minta UI original sebagai referensi |

### 3.5 Storage Upgrade

| Aspek | Original | Admin | Catatan |
|---|---|---|---|
| Tipe upgrade | `Items/Upgrades/Upgrade*.cs` (7 tipe) + core/unit tiers di original system | `StorageUpgrades.cs` 7 tipe + `StorageDefs.Upgrades/Tiers` | Nama tipe mirip; angka kapasitas/aturan harus dicocokkan 1:1 |
| Kapasitas tier | Ditentukan `StorageUnitTier`/original (perlu cek file tier detail) | `StorageDefs.Tiers`: 40,80,120,160,240,320,640 (`StorageDefs.cs:20-29`) | Cocok dengan nilai umum Magic Storage; tetap perlu bukti 1:1 ke source original |
| Penerapan upgrade | Original upgrade item behavior (perlu baca detail) | Tap unit sambil pegang upgrade: cek `Requires/Gives`, ubah tier, kurangi stack 1 (`StorageTiles.cs:129-177`) | Sederhana; perlu cek parity (hanya pada unit yang benar, pesan, sound, network) |
| Data saat upgrade | Original mempertahankan item di TE | `SetTier` hanya ubah kapasitas store (`StorageUnitEntity.SetTier`) | Aman secara struktur data, tapi tetap perlu test save/load setelah upgrade |

### 3.6 UI original vs admin (dan kompatibilitas BunnyLoader)

| Aspek | Original | Admin | Catatan |
|---|---|---|---|
| UI stack | tModLoader UIStates (`UI/*`, `CraftingGUI.cs`, `MagicUI`, dll) | Custom UI (`Common/UI/StorageUIState*`, `UiDraw`, `UiScale`, `PngButton`, native keyboard/chest hooks) | Admin UI lebih "mobile/native" tapi spec bilang UI admin buggy; pakai hanya sebagai referensi teknis |
| Fitur UI MSR-scope | Storage/Crafting UI kompleks (termasuk fitur di luar MSR) | Storage+Crafting+Stations tab; juga ada opsi native/vanilla layout | Harus dipangkas ke scope MSR |
| Mobile input | Original tidak ditargetkan ke BunnyLoader mobile | Ada `GUIInputRegionManager.Instance.RegisterInputRegion(...)` (`StorageSystem.BlockTouchUnder`) | Pola ini relevan untuk requirement touch-blocking, tapi perlu verifikasi API BunnyLoader |

---
## 4) API BunnyLoader yang dibutuhkan (berdasarkan source yang diaudit)

> Bukti API reference lokal: `/storage/emulated/0/Download/BunnyLoader-API` (`API-FULL.md`, `HOOKS.md`, `api/*.md`, `api.json`). Pengecekan dilakukan dengan `grep` pada file API itu.

### 4.1 API yang dipakai admin dan TERLIHAT ada di API reference
- `Terraria.ModLoader.Mod` + `HandlePacket(BinaryReader,int)` (`api/Terraria.ModLoader.md:722,734`) — dipakai `magicstorage.cs`.
- `ModTileEntity` (`api/Terraria.ModLoader.md:1709`) dengan `SaveData/LoadData/NetSend/NetReceive/Hook_AfterPlacement/Generic_HookPostPlaceMyPlayer` (`:1717-1733`) — dipakai `Content/TileEntities/StorageEntities.cs`, `Content/Tiles/StorageTiles.cs`.
- `ModTile`, `ModItem`, `ModSystem`, `ModContent.GetInstance<T>()` (`:931`) — dipakai luas.
- `TileEntity.TryGet<T>(x,y,out T)` (`api/Terraria.DataStructures.md:4576-4577`) — dipakai tiles/system.
- `TagCompound` / `TagIO` namespace IO ada (`api/Terraria.ModLoader.IO.md` menunjukkan `TagCompound` dan `TagIO` methods). Admin pakai `TagCompound`.
- `TileObjectData`, `PlacementHook`, `Main.tile`, `NetMessage`, `SoundEngine`, `Recipe`/`CreateRecipe` API tModLoader-style — dipakai admin; keberadaan detail signature perlu verifikasi per simbol saat implementasi, tapi pola umum ada di API tModLoader-like.

### 4.2 API/pola original yang TIDAK ditemukan di API reference lokal (atau perlu verifikasi)
- `Terraria.ModLoader.IO.ItemIO` **tidak ditemukan** di `api/Terraria.ModLoader.IO.md` maupun `api.json` (hasil grep kosong). Original sangat bergantung pada `ItemIO.Save/Load/Send/Receive` (`Common/Utils/Utility.ItemIO.cs`).
- `GUIInputRegionManager` / `RegisterInputRegion` (dipakai admin `Common/Systems/StorageSystem.cs: BlockTouchUnder`) **tidak ditemukan** di `api.json` / `API-FULL.md` (grep kosong). Ini blocker kompatibilitas UI mobile yang nyata.
- `Main.hideUI`/`Main.playerInventory`/`PlayerInput` behavior di mobile BunnyLoader: API simbol mungkin ada, tapi behavior sentuh/UI perlu verifikasi in-game (bukan bisa dibuktikan dari source saja).
- Hook/world-save invocation untuk `ModTileEntity.SaveData/LoadData`: method ada di API, tapi apakah dipanggil benar saat world save/load di BunnyLoader versi target adalah **open verification item** (sesuai spec).

### 4.3 API/kapabilitas yang dibutuhkan MSR (berdasarkan requirement)
- Tile/TileEntity save-load yang benar (untuk isi unit + heart stations + rekonstruksi).
- Serialisasi item penuh (type, stack, prefix, ModItem/GlobalItem data). Jika `ItemIO` tidak ada, perlu alternatif API BunnyLoader yang setara (harus dibuktikan dari source/API/examples).
- Mekanisme UI/touch input region untuk memblokir joystick/tombol game di balik UI.
- Akses recipe/station data untuk crafting dari network (atau implementasi recipe engine yang terbukti setara).
- Packet handling multiplayer-like APIs (`HandlePacket`) ada, tapi MSR scope single-player; jangan tambah netcode kompleks tanpa kebutuhan.

---

## 5) Missing API dan blocker

1. **ItemIO / serialisasi item penuh tidak terlihat di API ref lokal** (bukti grep kosong). Blocker langsung untuk requirement 3.2 (ModItem/GlobalItem data). Admin menghindari ini dengan menyimpan `id/prefix/stack` saja -> tidak memenuhi spec.
2. **GUIInputRegionManager tidak terlihat di API ref lokal**, padahal admin memakainya untuk block touch. Blocker/risiko untuk requirement 4.2 (UI tidak boleh tembus ke kontrol game).
3. **Belum terverifikasi**: `ModTileEntity.SaveData/LoadData` benar-benar dipanggil saat world save/load oleh BunnyLoader target (open item spec). Tanpa ini, persistence gagal walau kode compile.
4. **Belum terverifikasi**: perilaku `TileEntity.TryGet`/placement hooks/NetSend NetReceive pada environment BunnyLoader mobile target sama dengan ekspektasi tModLoader.
5. **Resep/crafting parity**: admin pakai recipe engine custom, bukan tModLoader recipe pipeline original. Risiko mismatch behavior/ingredient rules/mod recipes.
6. **Aset/lisensi**: source original ada di lokal; admin manifest mencantumkan MIT dan atribusi, tapi status izin copy/adapt kode/aset untuk repo MSR tetap perlu dicek sebelum dipakai ulang (sesuai spec 10/13.7).

---

## 6) Risiko kehilangan/duplikasi item

### Risiko tinggi
- **Format save admin hanya id/prefix/stack** (`ItemStore.ToSave/LoadSave`, `NetItems`): data ModItem/GlobalItem hilang saat save/load. Ini pelanggaran requirement 3.2.
- **Save/load hook belum diverifikasi**: kalau `SaveData/LoadData` tidak dipanggil, seluruh isi storage bisa hilang saat reload world.
- **Race/partial operation tanpa transaksi penuh**: `Transfer`/`RecipeLogic.Craft` punya rollback dasar, tapi belum ada bukti atomicity end-to-end saat UI + net + world save berinteraksi.
- **Network stale setelah place/kill/load**: admin resolve on-demand (lebih aman dari stale graph), tapi tetap bisa ada kasus unit/heart tidak ter-resolve jika owner/TE lookup gagal.

### Risiko sedang
- **Quick stack/deposit mengandalkan `Room/Insert/Take` berurutan** (`Transfer.cs:34-76`): kalau ada mismatch antara "room" dan "take/insert" (stack max/mod item behavior), bisa ada item tertinggal/terduplikasi. Perlu test edge case full/partial.
- **Unit break protection** ada (`CanKillTile` menolak jika ada isi), tapi destroy path Heart/komponen lain perlu dipastikan tidak bypass.
- **`LoadSave` menaikkan kapasitas ke jumlah slot saat load** (`ItemStore.cs:191-192`) — bisa menyembunyikan mismatch kapasitas/tier.
- **Remote client snapshot model** (admin netcode) kompleks; untuk MSR single-player sebaiknya tidak aktif dulu agar tidak menambah surface bug.

### Risiko rendah/terkontrol (dengan bukti kode)
- Deposit partial: admin `Insert` mengembalikan sisa, dan `DepositSlot` mengembalikan sisa ke inventory (`ItemStore.cs:86-91`, `Transfer.cs:34-43`) — sesuai arah requirement 2.1/18. Tetap perlu test in-game.
- Unloaded mod item: admin menyimpan placeholder `Type=-1, Id` saat load/save — lebih baik daripada drop, tapi belum sama dengan preservasi data penuh.

---

## 7) Rekomendasi urutan adaptasi (untuk MSR, jangan mulai implementasi sekarang)

1. **Fondasi project MSR (modular, scope 5 komponen saja)**
   - Ambil struktur minimal dari spec. Jangan bawa RemoteAccess/Locator/Portable/Automaton/Environment.
2. **Audit/putuskan format penyimpanan item (BLOCKER dulu)**
   - Jangan pakai `ItemStore` admin apa adanya. Butuh format yang menyimpan item penuh (minimal setara `ItemIO` original) atau alternatif BunnyLoader yang terbukti.
   - Verifikasi dulu ketersediaan API serialisasi item penuh di BunnyLoader (source/API/examples/runtime test).
3. **Storage Unit + Heart tile/entity minimal**
   - Port konsep TEStorageUnit/TEStorageHeart seperlunya. Pastikan SaveData/LoadData benar-benar terpanggil (test world save/load awal).
4. **NetworkScan/NetworkAccess**
   - Boleh pakai admin sebagai starting point (sederhana), tapi audit edge case place/break/load/multi-heart/no-heart. Pastikan tidak ada stale reference.
5. **Storage Access UI (fungsi dasar)**
   - Implement deposit/withdraw/view dulu, baru search/filter/sort. Pastikan touch input tidak tembus (verifikasi API input-region).
6. **Crafting Unit**
   - Pastikan pull bahan dari seluruh network (all units) dan konsumsi atomic (rollback jelas). Cocokkan perilaku original untuk scope MSR.
7. **Storage Upgrade**
   - Port 7 tipe upgrade sesuai original; pastikan upgrade tidak korup/hapus isi.
8. **Testing gate ketat**
   - Compile bukan bukti. Wajib in-game + save/load + edge case + no dup/loss + mobile touch.

---

## 8) Kode: bisa dipakai / perlu adaptasi / belum aman

### Bisa dipakai sebagai referensi/starting point (dengan audit)
- `Common/Storage/NetworkScan.cs` — algoritma sederhana, mudah dipahami.
- `Common/Game/NetworkAccess.cs` — pola resolve network by scan + owner + TE lookup.
- `Common/Storage/Transfer.cs` — alur deposit/withdraw/quick stack/pools punya rollback dasar (perlu test).
- `Content/Tiles/StorageTiles.cs` — pola guard "unit tidak bisa di-break kalau ada isi" dan upgrade flow dasar.
- `Common/Systems/StorageSystem.cs` — referensi lifecycle UI/mobile (tapi ada dependensi API yang belum terverifikasi).

### Perlu adaptasi besar
- `Common/Storage/ItemStore.cs` + `Common/Net/NetItems.cs` — ganti/ekstensi ke model serialisasi item penuh.
- `Content/TileEntities/StorageEntities.cs` — sesuaikan field/state dengan kebutuhan MSR original parity.
- `Common/Storage/Recipes.cs` + `Recipes/RecipeBook/Catalog` — verifikasi parity dengan original crafting behavior.
- `Common/UI/*` — adaptasi ke referensi UI original Magic Storage (bukan pakai admin UI apa adanya).
- `Common/Storage/StorageDefs.cs` — validasi tier/kapasitas/upgrade rules 1:1 terhadap original.

### Jangan dipakai/ditarik ke scope MSR (atau tunda)
- RemoteAccess/Locator/PortableAccess/Environment/Automaton/NPC drops/netcode multiplayer sync penuh (di luar scope 5 komponen).
- Klaim "works in multiplayer" / fitur native chest snapshot kompleks.

---

## 9) Bukti pemeriksaan yang dilakukan
- Listing struktur: `ls` original folder, `find` cs files, `ls Items/Upgrades`, zip listing `.bl`.
- Baca source admin (extracted dari zip): `ItemStore.cs`, `NetworkScan.cs`, `NetworkAccess.cs`, `StorageDefs.cs`, `StorageSystem.cs`, `StorageEntities.cs`, `StorageTiles.cs`, `StorageBlocks.cs`, `StorageUpgrades.cs`, `Transfer.cs`, `Recipes.cs`, `NetItems.cs`, `manifest.json`, `magicstorage.cs`.
- Baca source original: `TEAbstractStorageUnit.cs`, `TEStorageUnit.cs` (SaveData/LoadData/parts), `TEStorageComponent.cs`, `StorageComponent.cs`, `TEStorageHeart.cs` (grep operasi), `StorageWorld.cs`, `Utility.ItemIO.cs`.
- Cek API BunnyLoader lokal: grep pada `/storage/emulated/0/Download/BunnyLoader-API/api/*.md` dan `api.json` untuk `ModTileEntity`, `SaveData/LoadData`, `ItemIO`, `TagCompound`, `GUIInputRegionManager`, `HandlePacket`, `TileEntity.TryGet`.

## 10) Yang belum dibuktikan (tetap open)
- Semua item "Open Verification Items" dari spec (section 13) tetap open.
- Tidak ada build, tidak ada run in-game, tidak ada test save/load.
- Tidak ada verifikasi runtime BunnyLoader untuk hook SaveData/LoadData TileEntity.
- Tidak ada solusi serialisasi item penuh yang terbukti kompatibel BunnyLoader.
