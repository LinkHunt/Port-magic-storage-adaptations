# MSR Phase 0 - BunnyLoader Capability Verification

Tanggal: 2026-12-16  
Status umum: investigasi statis dari source. **Belum ada pengujian runtime / in-game / save-load.**  
Batasan: tidak mengubah implementasi MSR, tidak mengubah source referensi, tidak commit/push.

## Sumber yang dipakai

| Singkatan | Path |
|---|---|
| `BL-SRC` | `/data/local/tmp/opencode/bl-csharp-src/app/src/main/csharp/BunnyLoader` |
| `BL-API` | `/storage/emulated/0/Download/BunnyLoader-API` |
| `ORIG` | `/storage/emulated/0/Download/SteamWorkshop/Mods/Magic Storage/MagicStorage` |
| `ADMIN` | `/storage/emulated/0/Download/magicstorage.bl` (ZIP); file ekstrak di `/data/local/tmp/opencode/Common__*` |
| `AUDIT0` | `/data/local/tmp/opencode/ms_repo/audits/SOURCE_AUDIT.md` |

> Koreksi terhadap `AUDIT0`: status `NOT FOUND` di audit sebelumnya **hanya berlaku untuk generated API reference** (`API-FULL.md`, `api.json`, `types.txt`). Investigasi Phase 0 membaca source C# BunnyLoader dan menemukan API tersebut. Jadi statusnya bukan "tidak ada", melainkan "ada di source, tidak terdokumentasi di API reference".

---

## Ringkasan eksekutif

| Area | Status source | Status runtime | Kesimpulan singkat |
|---|---|---|---|
| Item serialization penuh | **VERIFIED** | **UNTESTED** | BunnyLoader punya `ItemIO.Save/Load` + hook `ModItem`/`GlobalItem`. Admin `ItemStore` (id/prefix/stack) tidak cukup. |
| TileEntity lifecycle | **VERIFIED** | **UNTESTED** | `SaveData/LoadData` punya call site nyata saat world save/load. Ada risiko jelas: cloud save dilewati, tile invalid saat load -> entity dibuang. |
| Mobile input region | **PARTIALLY VERIFIED** | **UNTESTED** | `GUIInputRegionManager.RegisterInputRegion` dipakai source BunnyLoader sendiri dan admin, tapi deklarasinya tidak ada di API reference lokal. |

Kesimpulan untuk tujuan akhir: **fondasi penyimpanan MSR didukung pada level source/API**, tetapi belum bisa dinyatakan aman sampai ada uji runtime save/load dan uji sentuh. Jangan mulai implementasi final sebelum spike test tersebut.

---

## 1. Item serialization

### 1.1 API yang ditemukan

Deklarasi utama:

- `BL-SRC/Terraria/ModLoader/IO/ItemIO.cs:5` - `public static class ItemIO`
  - `:7` `public static TagCompound Save(Item item)`
  - `:38` `public static Item Load(TagCompound tag)`
  - `:46` `public static void Load(Item item, TagCompound tag)`
  - `:62` `public static void Send(Item item, BinaryWriter writer, bool writeStack = false, bool writeFavorite = false)`
  - `:70` `public static void Receive(Item item, BinaryReader reader, bool readStack = false, bool readFavorite = false)`

Dukungan kontainer:

- `BL-SRC/Terraria/ModLoader/IO/TagCompound.cs:7` - `public class TagCompound`
  - `:19` `Get<T>(string key)`
  - `:32` `TryGet<T>(string key, out T value)`
  - `:49` `Set(string key, object? value, bool replace = false)`
  - `:91` `GetCompound(string key)`
  - `:93` `GetList<T>(string key)`
- `BL-SRC/Terraria/ModLoader/IO/TagConvert.cs:8-43` - `Normalize(object)`: `Item` -> `ItemIO.Save(item)` (`:20-21`), `IList` -> `List<object>` (`:34-41`).
- `BL-SRC/Terraria/ModLoader/IO/TagConvert.cs:63` - `TagCompound` -> `Item` lewat `ItemIO.Load`.
- `BL-SRC/Terraria/ModLoader/IO/TagConvert.cs:77-80` - konversi generic list, jadi `GetList<TagCompound>()` didukung.
- `BL-SRC/Terraria/ModLoader/IO/TagJson.cs:14-29,31-74,81-105` - tulis/baca JSON, termasuk nested `TagCompound` dan `List<object>`. Maksimal depth 128 (`:12,33,66`).

Hook data item:

- `BL-SRC/Terraria/ModLoader/ModItem.cs:289` `public virtual void SaveData(TagCompound tag) { }`
- `BL-SRC/Terraria/ModLoader/ModItem.cs:291` `public virtual void LoadData(TagCompound tag) { }`
- `BL-SRC/Terraria/ModLoader/GlobalItem.cs:26` `public virtual void SaveData(Item item, TagCompound tag) { }`
- `BL-SRC/Terraria/ModLoader/GlobalItem.cs:27` `public virtual void LoadData(Item item, TagCompound tag) { }`
- `BL-SRC/Terraria/ModLoader/ItemLoader.cs:611-628` `SavedText(ModItem)`: simpan `ModItem.SaveData` (`:615`) + semua `GlobalItem.SaveData` ke `BunnyLoader:GlobalItems` (`:617-624`).
- `BL-SRC/Terraria/ModLoader/ItemLoader.cs:630-645` `LoadText(ModItem)`: panggil `ModItem.LoadData` (`:635`) + `GlobalItem.LoadData` (`:636-642`).

Catatan dokumentasi: `ItemIO`, `ModItem.SaveData/LoadData`, `GlobalItem.SaveData/LoadData` **tidak muncul** di `BL-API/API-FULL.md`, `BL-API/types.txt`, maupun `BL-API/api.json` (grep kosong). STATUS = **VERIFIED dari source**, tidak dari dokumentasi generated.

### 1.2 Cakupan yang diminta

| Kebutuhan | Status | Bukti source |
|---|---|---|
| Vanilla Item | **VERIFIED** | `ItemIO.cs:21-23` simpan `mod="Terraria"` + `id=item.type`; `:50` load `type = tag.GetInt("id")` |
| Modded Item | **VERIFIED** | `ItemIO.cs:12-18` simpan `mod.Mod.Name` + `mod.Name`; `:51` `ModContent.TryFind(...)` saat load |
| Stack | **VERIFIED** | `ItemIO.cs:33` simpan bila `>1`; `:58` `item.stack = tag.GetInt("stack")` |
| Prefix | **VERIFIED** | `ItemIO.cs:24-32` vanilla/mod prefix; `:56-57` restore via `item.Prefix(...)` |
| ModItem custom data | **VERIFIED** | `ItemLoader.cs:615` (`SaveData`) dan `:635` (`LoadData`); diikat lewat `ItemIO.cs:16-17,55` |
| GlobalItem custom data | **VERIFIED** | `ItemLoader.cs:617-624` (simpan per globals) dan `:636-642` (load per globals) |
| Favorited | **VERIFIED** | `ItemIO.cs:34,59` (tambahan, bukan requirement) |
| Data custom lewat net send | **NOT SUPPORTED / TERBATAS** | `ItemIO.Send/Receive` hanya type+prefix(+stack+favorited): `ItemIO.cs:62-76`. Tidak membawa `data`/GlobalItem. |

Status runtime untuk semua baris di atas: **UNTESTED**.

### 1.3 Contoh penggunaan yang benar-benar didukung source

Pola ini identik dengan yang dipakai original Magic Storage (`ORIG/Components/TEStorageUnit.cs:551` dan `:559`), dan semua API-nya terbukti ada di `BL-SRC`:

```csharp
using System.Linq;
using Terraria.ModLoader.IO;

public override void SaveData(TagCompound tag)
{
    tag["items"] = items.Select(ItemIO.Save).ToList();
}

public override void LoadData(TagCompound tag)
{
    items.Clear();
    foreach (TagCompound saved in tag.GetList<TagCompound>("items"))
    {
        Item item = ItemIO.Load(saved);
        if (!item.IsAir) items.Add(item);
    }
}
```

Bukti dukungan: `ItemIO.cs:7,38`, `TagCompound.cs:13-17,93`, `TagConvert.cs:77-80`, `TagJson.cs:65-70,98-105`.

Alternatif item tunggal juga didukung:

```csharp
tag["item"] = ItemIO.Save(item);   // atau: tag["item"] = item;
Item restored = tag.Get<Item>("item");
```

Bukti: `TagConvert.cs:20-21` dan `:63`.

### 1.4 Perbandingan dengan original Magic Storage dan admin

| Aspek | Original | BunnyLoader | Admin `.bl` |
|---|---|---|---|
| API utama | `ItemIO.Save/Load` (`ORIG/.../Utility.ItemIO.cs:16,92`) | `ItemIO.Save/Load` (`BL-SRC/.../IO/ItemIO.cs:7,38`) - nama & peran sama | Tidak pakai `ItemIO`; pakai id string |
| Format storage unit | `List<TagCompound>` dari `ItemIO.Save` (`TEStorageUnit.cs:551`) | Bendungannya didukung (`TagCompound.GetList<T>`) | `{i,p,s}` saja (`ADMIN Common/Storage/ItemStore.cs:151,159`) |
| Safe load | `Utility.SafelyLoadItem` try/catch + fallback (`Utility.ItemIO.cs:12-17`) | Tidak ada wrapper setara di `BL-SRC` (grep `SafelyLoadItem` kosong). `ItemLoader.SavedText` punya catch di jalur pointer (`:604-607`), tapi `ItemIO.Load` memanggil `ItemLoader.LoadText` langsung (`:55`), dan `LoadText` memanggil `instance.LoadData` tanpa try/catch (`:635`) | Tidak ada; unloaded mod jadi placeholder `Type=-1` |
| ModItem/GlobalItem | Dikelola `ItemIO` tModLoader | Dikelola eksplisit di `ItemLoader.cs:611-645` | Tidak dikelola |

**Keputusan perbandingan:** admin `ItemStore`/`NetItems` (`ADMIN Common/Net/NetItems.cs:10,17,38,88`) hanya menyimpan `Id,Prefix,Stack`. Itu **tidak boleh** dipakai sebagai format final MSR. Format final harus memakai `ItemIO.Save/Load` per item.

### 1.5 Batasan & risiko item serialization

- **UNTESTED**: belum ada bukti runtime bahwa `TagCompound` hasil `ItemIO.Save` benar-benar termuat ulang setelah world restart di perangkat target.
- **PARTIALLY VERIFIED**: error handling. Original punya `SafelyLoadItem`; BunnyLoader tidak. MSR perlu wrapper sendiri (try/catch + item fallback) supaya satu item rusak tidak menggagalkan seluruh unit.
- `ItemIO.Send/Receive` **tidak** membawa custom data. Untuk MSR single-player ini tidak masalah, tapi jangan dipakai untuk sinkronisasi item antar klien.
- `TagJson` membatasi depth 128 (`TagJson.cs:12,33,66`). Storage unit flat list aman; jangan membuat nested structure dalam.
- `ItemIO.Save` hanya menyimpan data jika `ModItem.SaveData` di-override (`ItemLoader.cs:615`). Item mod yang tidak meng-override tidak punya data tambahan untuk disimpan - ini bukan bug MSR.

---

## 2. TileEntity lifecycle

### 2.1 Registrasi

- `BL-SRC/Terraria/ModLoader/ModTileEntity.cs:10` - `public abstract class ModTileEntity : ModType`
- `BL-SRC/Terraria/ModLoader/ModTileEntity.cs:25` - `protected sealed override void Register() => TileEntityHooks.Register(this);`
- `BL-SRC/Terraria/ModLoader/ModType.cs:13-19` - `ILoadable.Load` memanggil `Load()` lalu `Register()`.
- `BL-SRC/Terraria/ModLoader/Mod.cs:126-130` - `Autoload` menambahkan semua `ILoadable` (`:141-144` syarat autoload).
- `BL-SRC/Terraria/ModLoader/Core/TileEntityHooks.cs:38-62` - `Register` menyimpan template, `ByKey`, dan memasang hook world sekali (`ItemHooks.Once("TileEntities", ...)`).

STATUS: **VERIFIED** (source).

### 2.2 SaveData / LoadData

- Deklarasi: `BL-SRC/Terraria/ModLoader/ModTileEntity.cs:70` `SaveData(TagCompound)`, `:72` `LoadData(TagCompound)`.
- Call site SAVE: `BL-SRC/Terraria/ModLoader/Core/TileEntityHooks.cs:333-359`
  - `:47` pasang `On_WorldFile.InternalSaveWorld`
  - `:333-338` hook memanggil `orig(...)` lalu `Save()`
  - `:336` **cloud saving dilewati** (`if (useCloudSaving) return;`)
  - `:347-354` setiap entity di `ByID.Values` dipanggil `entity.SaveData(tag)`, lalu ditulis ke JSON
  - `:359` tulis ke file
- Call site LOAD: `BL-SRC/Terraria/ModLoader/Core/TileEntityHooks.cs:289-331`
  - `:47` pasang `On_WorldFile.LoadWorld`
  - `:289-292` hook memanggil `orig(...)` lalu `Load()`
  - `:287` file data = `Main.worldPathName + ".bl.json"`
  - `:304-309` entitas dengan mod tidak ditemukan disimpan di `Unloaded`
  - `:310-322` baca posisi, validasi `WorldGen.InWorld` + `IsTileValidForEntity`
  - `:323-327` buat entity baru via `Create(...)`, panggil `entity.LoadData(...)`, lalu `Add(entity)`
- Bersih-bersih world: `:273-285` `Clear()` mengosongkan `ByID`, `ByPosition`, `Unloaded` dan reset `nextId`.

STATUS: **VERIFIED** (source call site). Runtime: **UNTESTED**.

### 2.3 Rekonstruksi setelah reload

- `TileEntityHooks.Create` `:70-78` membuat instance baru dari template, mengisi `Mod`, `Type`, `ID`, `Position`.
- `TileEntityHooks.Add` `:80-87` mengisi `ByID` dan `ByPosition`.
- `TileEntityHooks.At` `:68` lookup by posisi.
- `BL-SRC/Terraria/DataStructures/TileEntity.TML.cs:9-24` - `TileEntity.TryGet<T>(int,int,out T)` dan `TryGet<T>(Point16,out T)` memakai `TileEntityHooks.At`.
- Placement: `ModTileEntity.cs:39-52` `Generic_HookPostPlaceMyPlayer`; `TileEntityHooks.cs:104-118` `Place/Kill`.
- Net (single-player MSR tidak bergantung): `TileEntityHooks.cs:144-145,195-196` `NetSend/NetReceive`.

STATUS: **VERIFIED** (source). Runtime: **UNTESTED**.

### 2.4 Risiko kehilangan / duplikasi item

| Risiko | Bukti | Dampak MSR |
|---|---|---|
| Cloud save tidak menyimpan data TileEntity mod | `TileEntityHooks.cs:336` | Jika world disimpan lewat cloud, isi Storage Unit bisa tidak tersimpan. Perlu dihindari/didokumentasikan. |
| Entity dibuang saat load kalau tile tidak valid | `TileEntityHooks.cs:310-322` | Storage Unit yang framing/ticenya berubah bisa kehilangan seluruh isi. Kritis. |
| `LoadData` gagal tapi entity tetap ditambahkan | `TileEntityHooks.cs:324-327` (exception hanya dilog) | State parsial bisa masuk ke network. Perlu validasi internal MSR setelah load. |
| `SaveData` gagal tapi entri tetap ditulis | `TileEntityHooks.cs:349-354` | Tag bisa kosong/parsial; butuh test save/load nyata. |
| Mod tidak terpasang saat load | `TileEntityHooks.cs:304-309,346` | Data disimpan sebagai `Unloaded`, tidak bisa diakses sampai mod aktif. Tidak hilang dari file, tapi tidak tersedia. |
| `Clear()` menghapus `Unloaded` | `TileEntityHooks.cs:277` | Setelah world clear/regenerate, data mod yang hilang tidak lagi dibawa. |
| Urutan hook save | `TileEntityHooks.cs:335-337` (`orig` dulu, baru `Save`) | Jika proses mati di antara, world vanilla tersimpan tapi data mod bisa stale. **UNTESTED** secara runtime. |

---

## 3. Mobile UI input

### 3.1 API yang ditemukan

Pemakaian nyata di source BunnyLoader sendiri:

- `BL-SRC/Terraria/UI/UserInterface.cs:203-215` - `internal void RegisterRegions()`: ambil `GUIInputRegionManager.Instance` (`:206`), untuk setiap child `UIState` yang tidak `IgnoresMouseInteraction` (`:210`), hitung `CalculatedStyle d = element.GetDimensions()` (`:211`), lalu `manager.RegisterInputRegion(new Rectangle(...))` (`:213`).
- `BL-SRC/Terraria/UI/UIInput.cs:78-98` - `Capture()` memanggil `ui.RegisterRegions()` untuk UI yang baru digambar (`:92-95`).
- Pemakaian langsung lain:
  - `BL-SRC/Terraria/ModLoader/Config/ConfigMenu.cs:742,1064,1468,1619`
  - `BL-SRC/Terraria/ModLoader/Core/AccessorySlotPanel.cs:303,424,499` (`:424` menunjukkan return value bertipe `bool`)
  - `BL-SRC/Terraria/ModLoader/Core/HostSettingsMenu.cs:125`
  - `BL-SRC/Terraria/ModLoader/Core/ServerSyncMenu.cs:399`
  - `BL-SRC/Terraria/ModLoader/Core/BestiaryFilterScroll.cs:109,126`
- `BL-SRC/Terraria/UI/CalculatedStyle.cs` ada sebagai tipe UI.

STATUS: **PARTIALLY VERIFIED** - pemakaian source jelas, tetapi deklarasi class `GUIInputRegionManager` tidak ditemukan di `BL-SRC` maupun di `BL-API/API-FULL.md`, `api.json`, `types.txt`, `raw-blapi`, dan tidak ditemukan sebagai string di `/data/local/tmp/opencode/BunnyLoader.dll` (kemungkinan berada di assembly game). Admin `.bl` juga memakainya, jadi akses dari kode mod masuk akal, tapi tetap perlu uji kompilasi/runtime.

### 3.2 Contoh yang benar-benar didukung source

Automatic (disarankan untuk UI berbasis `UIState`/`UIElement`):

```csharp
ui.SetState(myStorageUIState);
// BunnyLoader UIInput.Capture -> UserInterface.RegisterRegions()
// -> RegisterInputRegion untuk child yang punya dimensi
```

Bukti: `UIInput.cs:78-98`, `UserInterface.cs:203-215`.

Manual (dipakai BunnyLoader sendiri dan admin):

```csharp
GUIInputRegionManager.Instance.RegisterInputRegion(new Rectangle(x, y, w, h));
```

Bukti: `UserInterface.cs:206-213`, `AccessorySlotPanel.cs:424`.

Bandingan admin:

- `ADMIN Common/Systems/StorageSystem.cs:297-308` `BlockTouchUnder()` memanggil `GUIInputRegionManager.Instance`, lalu `UiScale.ToScreenRect(new CalculatedStyle(x,y,w,h), k)` dan `RegisterInputRegion(r)`.
- Dipanggil tiap frame saat UI terbuka: `:334` dan `:381`.

### 3.3 Yang tidak tersedia

- `UiScale` dan `ToScreenRect` **tidak ditemukan** di `BL-SRC` (grep kosong). Ini helper milik admin, bukan API BunnyLoader. MSR tidak boleh menganggapnya resmi; gunakan `CalculatedStyle`/`GetDimensions()` atau konversi koordinat sendiri yang terverifikasi.
- Tidak ditemukan API high-level "matikan semua kontrol game saat UI aktif" di source yang dibaca. Yang ada halaman/regione registration.
- Return value `RegisterInputRegion` bertipe `bool` (`AccessorySlotPanel.cs:424`), tetapi arti semantiknya **UNTESTED/UNKNOWN** dari source yang tersedia. Admin mengabaikannya.

### 3.4 Risiko mobile

- Waktu registrasi penting: `UIInput.Capture` memproses antrian `drawn` lalu `RegisterRegions()` (`UIInput.cs:87-98`). Jika custom UI tidak digambar sebagai `UIState` child, harus mendaftar manual seperti admin.
- Skala koordinat: admin memakai helper sendiri `UiScale`; MSR perlu memastikan koordinat region sesuai layar/scale perangkat. **UNTESTED**.
- Touch pass-through ke joystick/tobol game tidak bisa dibuktikan dari compile/source saja. **UNTESTED** - wajib diuji di game mobile.
- Keyboard/native keyboard admin adalah sistem terpisah; tidak termasuk verifikasi Phase 0 ini.

---

## 4. API tidak tersedia / tidak ditemukan (ringkasan)

| Item | Status | Catatan |
|---|---|---|
| `Terraria.ModLoader.IO.ItemIO` di generated API docs | **NOT FOUND** di docs, **VERIFIED** di source | Tidak hilang dari runtime source; kemungkinan generator API tidak memasukkannya. |
| Deklarasi `GUIInputRegionManager` di source lokal / API docs | **NOT FOUND** | Pemakaiannya **VERIFIED** di source BunnyLoader + admin. |
| `UiScale` / `ToScreenRect` sebagai API BunnyLoader | **NOT FOUND** | Admin-only helper. |
| `SafelyLoadItem` / `SafelyReadItem` di BunnyLoader | **NOT FOUND** | Perlu dibuat di MSR. |
| `ItemIO.Send/Receive` untuk custom data | **NOT SUPPORTED** | Hanya type/prefix/stack/favorited. |

---

## 5. Perbandingan kebutuhan original Magic Storage vs BunnyLoader

| Kebutuhan MSR / original | Original | BunnyLoader Phase 0 | Status |
|---|---|---|---|
| Simpan item penuh per unit | `ItemIO.Save` per item (`TEStorageUnit.cs:551`) | `ItemIO.Save` tersedia (`ItemIO.cs:7`) | **VERIFIED** source, **UNTESTED** runtime |
| Muat ulang item | `Utility.SafelyLoadItem` + `ItemIO.Load` (`Utility.ItemIO.cs:12-17`) | `ItemIO.Load` ada (`:38`), tapi tanpa safe wrapper | **PARTIALLY VERIFIED** |
| ModItem/GlobalItem data | Dikelola ItemIO tModLoader | Dikelola eksplisit `ItemLoader.cs:611-645` | **VERIFIED** source |
| Save/load TileEntity oleh engine | tModLoader engine | `TileEntityHooks` hook nyata (`TileEntityHooks.cs:289-359`) | **VERIFIED** source, **UNTESTED** runtime |
| Rekonstruksi TE setelah reload | TE world data | JSON `.bl.json` + `Create/Add` (`:70-87,323-327`) | **VERIFIED** source |
| Touch UI tidak tembus ke kontrol game | UI tModLoader (mobile bukan target utama) | `GUIInputRegionManager` + auto regions (`UserInterface.cs:203-215`) | **PARTIALLY VERIFIED** |

---

## 6. Keputusan teknis untuk MSR

1. **Lanjut ke fondasi storage, tapi dengan format item penuh.**  
   Gunakan `List<TagCompound>` dari `ItemIO.Save` di `StorageUnitEntity.SaveData/LoadData`. Jangan adopsi `ItemStore.ToSave/LoadSave` admin sebagai format akhir.

2. **Buat wrapper aman ala `SafelyLoadItem`.**  
   Bungkus `ItemIO.Load` dengan try/catch dan fallback item, karena BunnyLoader tidak menyediakan wrapper setara. Ini belum implementasi - hanya keputusan desain.

3. **Gunakan `ModTileEntity.SaveData/LoadData` untuk isi unit dan state heart.**  
   Call site sudah terbukti di source. Namun sebelum klaim "save/load verified", lakukan uji runtime: deposit item vanila+modded, prefix, save, restart game, buka world, withdraw, cek duplication/loss.

4. **Jangan andalkan cloud saving untuk data MSR.**  
   `TileEntityHooks.cs:336` melewati cloud save. Dokumentasikan sebagai batasan atau pastikan world disimpan lokal saat pengujian.

5. **Jaga validitas tile saat load.**  
   Karena entity dibuang jika `IsTileValidForEntity` gagal (`TileEntityHooks.cs:310-322`), desain Storage Unit harus memastikan tile/framing stabil. Uji kasus place/break/reload.

6. **UI mobile:** gunakan `UIState`/`UIElement` agar BunnyLoader auto-register region (`UIInput.cs:78-98`). Jika ada panel custom-drawn, daftarkan manual `GUIInputRegionManager.Instance.RegisterInputRegion(...)`. Jangan pakai `UiScale` admin sebagai API resmi. Uji sentuh di perangkat.

7. **Single-player:** jangan bangun ulang netcode admin. `ItemIO.Send/Receive` tidak menyimpan custom data, jadi tidak layak untuk sinkronisasi item kaya data.

8. **Status gate:** Phase 0 hanya menyatakan dukungan di level source. Semua yang bertanda **UNTESTED** harus tetap UNTESTED sampai ada bukti pengujian. Implementasi MSR belum dimulai dan tidak ada commit/push dalam investigasi ini.

---

## 7. Bukti perintah yang dijalankan (ringkas)

- `grep` `ItemIO|SaveData|LoadData` pada `BL-SRC` -> menemukan `IO/ItemIO.cs`, `ModItem.cs`, `GlobalItem.cs`, `ItemLoader.cs`, `ModTileEntity.cs`, `Core/TileEntityHooks.cs`.
- `read` `BL-SRC/Terraria/ModLoader/IO/ItemIO.cs`, `TagCompound.cs`, `TagConvert.cs`, `TagJson.cs`, `ModTileEntity.cs`, `ModType.cs`, `Mod.cs`, `Core/TileEntityHooks.cs`, `Terraria/DataStructures/TileEntity.TML.cs`, `Terraria/UI/UserInterface.cs`, `Terraria/UI/UIInput.cs`.
- `grep` `GUIInputRegionManager|RegisterInputRegion` pada `BL-SRC` -> 12 call site; pada `BL-API` -> tidak ada.
- `grep` `ItemIO` pada `BL-API/API-FULL.md`, `types.txt`, `api.json` -> tidak ada.
- `grep` `UiScale|SafelyLoadItem` pada `BL-SRC` -> tidak ada.
- `grep` `ItemIO.Load|ItemIO.Save|SafelyLoadItem` pada `ORIG/Common/Utils/Utility.ItemIO.cs` dan `ORIG/Components/TEStorageUnit.cs` -> baris seperti tercantum di atas.
- `grep` `BlockTouchUnder|RegisterInputRegion` pada file admin ekstrak -> `Common__Systems__StorageSystem.cs:297-308`.
