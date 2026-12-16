# PHASE1_VALIDATION.md

Tanggal audit: 2026-12-16 (statis, tanpa build/runtime)  
Branch diaudit: `feature/msr-storage-foundation` (HEAD: `e63845a Fix accepted item count in Storage Heart deposit`)  
Ruang lingkup: `Magic storage rework/mod-skeleton/` (kode implementasi fase foundation)

## Metode / bukti
- Kode branch dibaca langsung dari worktree.
- API BunnyLoader diverifikasi ke source lokal: `/data/local/tmp/opencode/bl-csharp-src/app/src/main/csharp/BunnyLoader/Terraria/ModLoader/` dan `.../Core/`.
- Perilaku original dibandingkan ke source terpilih di repo: `Magic storage source code/original/Components/*`.
- **Tidak ada build. Tidak ada runtime test.**

## Ringkasan
Ditemukan 1 issue keamanan data yang nyata (CanKillTile origin mismatch), beberapa mismatch perilaku vs original, dan beberapa item yang butuh runtime test. Tidak ada klaim compile/runtime berhasil.

## Temuan

### F1 — CanKillTile mengecek entity di koordinat tile yang diklik, bukan origin 2x2
- **Kategori:** LOGIC ISSUE (risiko kehilangan item)
- **File/baris:** `Magic storage rework/mod-skeleton/Tiles/StorageTiles.cs:41-47` (`CanKillTile` memanggil `TileEntity.TryGet(i, j, out StorageUnitEntity unit)` langsung dengan `i,j`).
- **Bukti BunnyLoader:** `TileHooks.cs:215-223` meneruskan `i,j` apa adanya ke `ModTile.CanKillTile(i, j, ref damaged)` (tanpa normalisasi origin). `TileEntityHooks.At/ByPosition` memakai key posisi exact (`TileEntityHooks.cs:65-69, 92-99`), dan entity ditempatkan pada top-left (`ModTileEntity.cs:44-53` memakai `TileObjectData.TopLeft(i,j)` lalu `Place(topLeft.X, topLeft.Y)`).
- **Bukti original:** `Magic storage source code/original/Components/StorageComponent.cs:126-130` menyesuaikan ke origin tile (`TileFrameX/Y % 36 == 18` lalu `i--/j--`) saat perlu resolve TE dari koordinat tile.
- **Dampak:** Untuk tile 2x2, klik pada sel non-origin dapat gagal menemukan entity; `CanKillTile` lalu return `true` sehingga unit berisi bisa dihancurkan. `KillMultiTile` tetap dipanggil dengan origin oleh BunnyLoader (`TileObjectHooks.cs:75`), jadi entity bisa di-kill setelah tile hancur -> potensi kehilangan isi.
- **Rekomendasi:** Normalisasi ke origin dulu (mis. `Point16 origin = TileObjectData.TopLeft(i, j);` / adjust frame) lalu cek `TryGet` di origin. Terapkan pola yang sama untuk semua akses TE berbasis koordinat tile.

### F2 — Deposit memutasi `Item.stack` milik caller secara in-place
- **Kategori:** LOGIC ISSUE / NEEDS RUNTIME TEST
- **File/baris:** `Magic storage rework/mod-skeleton/Components/StorageHeartEntity.cs:37-54` (`source.stack = remaining` di dalam loop; return accepted).
- **Bukti kode:** Loop mengurangi `remaining` dan menulis balik ke `source.stack` setiap iterasi (`:45-47`). `Insert` membaca `source.stack`/`maxStack` dan clone (`Storage/StorageUnitEntity.cs:54-68`).
- **Bukti original (perilaku acuan):** Original mengelola deposit/transfer dengan alur storage/heart yang lebih kaya (lihat `Components/TEStorageHeart.cs` dan UI/transfer terkait); foundation ini menyederhanakan.
- **Dampak:** Secara desain bisa benar jika caller memang mengharapkan sisa stack tetap di item pemain, tetapi berisiko jika caller mengasumsikan item source tidak termutasi saat gagal/parsial. Perlu kontrak API jelas.
- **Rekomendasi:** Dokumentasikan kontrak "mutates source stack to remainder" secara eksplisit; pertimbangkan API yang juga mengembalikan remainder/accepted dengan jelas dan tambahkan test unit/in-game untuk partial deposit.

### F3 — Tidak ada merge stack; satu deposit dapat memecah/mengisi slot dengan cara tidak sama seperti original
- **Kategori:** LOGIC ISSUE (perilaku beda dari original)
- **File/baris:** `Magic storage rework/mod-skeleton/Storage/StorageUnitEntity.cs:47-68` (komentar "does not merge stacks" dan implementasi selalu `items.Add(stored)`).
- **Bukti original:** Original StorageUnit/TEStorageUnit menyimpan/menangani item stack dengan mekanisme merge/compact (`Components/TEStorageUnit.cs`, `Components/TEAbstractStorageUnit.cs`; ada compact/stack handling di source original).
- **Dampak:** Kapasitas efektif jauh lebih buruk dari original; deposit berulang item sama akan menghabiskan slot cepat. Berbeda dari perilaku Magic Storage yang diharapkan user.
- **Rekomendasi:** Tandai sebagai limitasi foundation; sebelum fase lanjut, rancang merge berbasis kesetaraan item penuh (termasuk mod/global data) agar tidak menggabungkan item modded yang tidak setara.

### F4 — Withdraw tidak memeriksa `Inactive` (deposit memeriksa)
- **Kategori:** LOGIC ISSUE
- **File/baris:** `Magic storage rework/mod-skeleton/Storage/StorageUnitEntity.cs:71-89` (`WithdrawSlot` tidak cek `Inactive`); bandingkan `Insert` cek `Inactive` (`:56-57`).
- **Bukti kode:** `GetStorageUnits()` memang mem-filter unit inactive (`Storage/StorageNetwork.cs:109-113`), tetapi `WithdrawSlot` publik bisa dipanggil langsung pada entity.
- **Dampak:** Jalur internal lain di masa depan bisa menarik item dari unit inactive, tidak konsisten dengan model akses.
- **Rekomendasi:** Tentukan aturan resmi (inactive = tidak bisa deposit/withdraw) dan enforce di API entity atau di semua call site.

### F5 — `CanKillTile` tidak menormalisasi origin untuk multi-tile 2x2 (duplikat dampak F1, khusus kasus entity missing)
- **Kategori:** API ISSUE / LOGIC ISSUE
- **File/baris:** `Magic storage rework/mod-skeleton/Tiles/StorageTiles.cs:41-47`.
- **Bukti BunnyLoader:** `TileObjectData.TopLeft(int,int)` tersedia dan dipakai oleh hook placement (`ModTileEntity.cs:46-53`). `TileEntity.TryGet<T>(int,int,out T)` butuh posisi entity (`TileEntity.TML.cs:9-15`).
- **Dampak:** API usage tidak sesuai pola koordinat TE untuk multi-tile.
- **Rekomendasi:** Gunakan `TileObjectData.TopLeft(i,j)` sebelum `TileEntity.TryGet`.

### F6 — `KillMultiTile` mengandalkan origin dari BunnyLoader (saat ini OK, tapi perlu dicatat)
- **Kategori:** NEEDS RUNTIME TEST
- **File/baris:** `Magic storage rework/mod-skeleton/Tiles/StorageTiles.cs:28-29,49-50`.
- **Bukti BunnyLoader:** `TileObjectHooks.cs:75` memanggil `KillMultiTile(left, top, ...)` dengan origin top-left.
- **Dampak:** Aman secara statis untuk BL ini; tetap perlu uji runtime karena perilaku bisa berbeda antar versi/edge case.
- **Rekomendasi:** Pertahankan, tambah test place/break.

### F7 — Network scan hanya resolve 1-heart network; tile 2x2/1x1 tampak tertangani secara statis
- **Kategori:** NEEDS RUNTIME TEST
- **File/baris:** `Magic storage rework/mod-skeleton/Storage/StorageNetwork.cs:38-122`.
- **Bukti kode:** `KindAt` mengenali tile type Heart/Unit/Connector (`:38-55`). Owner dinormalisasi dengan `TileObjectData.TopLeft(current.X, current.Y)` (`:84-86`). Units diambil dari owner bertipe Unit (`:109-113`).
- **Bukti BunnyLoader:** `TileEntity.TryGet<T>` tersedia (`TileEntity.TML.cs:9-15`). `TileObjectData.TopLeft` dipakai oleh BL (`ModTileEntity.cs:46`).
- **Dampak:** Secara statis 2x2 (Heart/Unit) dan 1x1 (Connector) ditangani. Belum teruji untuk kasus frame/origin aneh, tile belum placed sempurna, entity missing, multi-heart, network besar.
- **Rekomendasi:** Runtime test: hubungkan heart 2x2 + beberapa unit 2x2 + connector 1x1; putus/sambung; load ulang world.

### F8 — Validasi IsTileValidForEntity 2x2 bergantung pada frame origin
- **Kategori:** NEEDS RUNTIME TEST
- **File/baris:** `Components/StorageHeartEntity.cs:19-29` (`TileFrameX==0 && TileFrameY==0`), `Storage/StorageUnitEntity.cs:31-41` (`TileFrameX % 36 == 0 && TileFrameY % 36 == 0`).
- **Bukti original:** Original storage component juga memakai pola frame untuk origin/hover (`StorageComponent.cs:126-130`).
- **Bukti BunnyLoader:** `IsTileValidForEntity` dipakai saat placement/load (`ModTileEntity.cs:55-59`, TileEntityHooks load path).
- **Dampak:** Pola ini umum, tapi perlu verifikasi runtime di BL karena framing/placement bisa berbeda.
- **Rekomendasi:** Test place + save/load + reload.

### F9 — Error handling LoadData menelan exception per-item (diam)
- **Kategori:** LOGIC ISSUE (risiko silent data loss)
- **File/baris:** `Magic storage rework/mod-skeleton/Storage/StorageUnitEntity.cs:106-126` (catch kosong dengan komentar).
- **Bukti Phase 0/BunnyLoader:** ItemIO/TagCompound ada, tapi runtime behavior item mod missing/corrupt belum diuji.
- **Dampak:** Item rusak bisa hilang tanpa jejak; user tidak tahu ada data yang dibuang.
- **Rekomendasi:** Tambah logging terstruktur + quarantine count/marker; jangan diam tanpa jejak.

### F10 — SaveData/LoadData TileEntity belum terbukti runtime di BL
- **Kategori:** NEEDS RUNTIME TEST
- **File/baris:** `Components/StorageHeartEntity.cs:56-64`, `Storage/StorageUnitEntity.cs:91-127`.
- **Bukti BunnyLoader:** `ModTileEntity.SaveData/LoadData` virtual ada (`ModTileEntity.cs:70-72`); hook call sites ada di `TileEntityHooks.cs` (save/load world hooks). Phase 0 menandai UNTESTED.
- **Dampak:** Bisa compile tapi tidak persist dengan benar.
- **Rekomendasi:** Lakukan spike save/load world lokal (bukan cloud).

### F11 — Tidak ada NetSend/NetReceive untuk isi unit/heart
- **Kategori:** NEEDS RUNTIME TEST / LOGIC ISSUE (tergantung target)
- **File/baris:** `StorageUnitEntity.cs` dan `StorageHeartEntity.cs` tidak override `NetSend/NetReceive`.
- **Bukti BunnyLoader:** `ModTileEntity` menyediakan `NetSend/NetReceive` (`ModTileEntity.cs:74-76`) dan TileEntityHooks memanggilnya.
- **Dampak:** MSR scope single-player, jadi bukan blocker langsung; tapi bisa jadi masalah untuk sinkronisasi/UI/runtime tertentu.
- **Rekomendasi:** Catat sebagai out-of-scope/risiko; verifikasi single-player.

### F12 — Potensi compile issue: tidak ada `.csproj`/build target di mod-skeleton repo
- **Kategori:** COMPILE ISSUE (lingkungan/build setup, bukan bukti syntax error)
- **File/baris:** `Magic storage rework/mod-skeleton/` hanya berisi `.cs`, `manifest.json`, asset; tidak ada project file.
- **Bukti:** inspeksi folder mod-skeleton.
- **Dampak:** Build tidak bisa diklaim; kompilasi nyata tergantung kerangka ModSources/BL Editor user.
- **Rekomendasi:** Jangan klaim compile. Build/test harus dilakukan di kerangka ModSources BL yang benar.

## Cek spesifik yang diminta

1. **API/override vs BunnyLoader:** Signature utama cocok secara statis (`ModTile.SetStaticDefaults/CanKillTile/KillMultiTile`, `ModTileEntity.IsTileValidForEntity/SaveData/LoadData/Kill/Generic_HookPostPlaceMyPlayer`, `TileEntity.TryGet<T>`). Tidak ada bukti compile; ada isu penggunaan origin (F1/F5).
2. **Compile/namespace/lifecycle:** Namespace `magicstoragerework` konsisten dengan manifest id. Lifecycle TE dasar ada (validasi + hook placement + save/load). Risiko build setup (F12).
3. **TileObjectData placement & TileEntity registration:** `Style2x2` + `HookPostPlaceMyPlayer` untuk Heart/Unit, `Style1x1` untuk Connector. Registrasi TE terjadi via `ModTileEntity`/TileEntityHooks BL (source-verified). Runtime belum diuji.
4. **Network scan 2x2 dan 1x1:** Secara statis didukung (`KindAt` + `TileObjectData.TopLeft`). Butuh runtime test (F7).
5. **Keamanan deposit/withdraw:** Ada risiko CanKillTile salah origin (kehilangan item saat break). Deposit mutates source in-place (kontrak perlu jelas). Withdraw/insert tidak merge (beda perilaku original) dan withdraw tidak cek inactive.
6. **Bandingkan dengan original:** Original punya merge/compact/transfer behavior lebih lengkap; foundation ini sengaja sederhana tapi berbeda nyata (tanpa merge, tanpa network graph original).

## Status verifikasi
- SOURCE VERIFIED: ya (untuk temuan yang dirujuk di atas).
- COMPILE VERIFIED: tidak.
- RUNTIME TESTED: tidak.
