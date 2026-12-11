# WorldItem.New(Item) - Runtime Test Investigation (BunnyLoader C#)

Tanggal investigasi: 2026-12-11

Status: investigasi source/API. Test runtime **belum dijalankan** karena sesi ini tidak punya `dotnet` dan device `adb`.

Fokus: mencari prosedur test paling kecil untuk memastikan `WorldItem.New(Item)` bisa dipakai membuat item dunia dengan data `ModItem`, lalu dimasukkan ke slot `Main.item` yang bebas, terlihat di dunia, dan bisa di-pickup tanpa kehilangan data.

Sumber yang dibaca:

- BunnyLoader API dump: `/storage/emulated/0/Download/BunnyLoader-API/api.json`
- BunnyLoader C# source mirror: `/data/local/tmp/opencode/bl-csharp-src/app/src/main/csharp/BunnyLoader/`
- Generated wrapper di `BunnyLoader.dll` (IL `Terraria.WorldItem.g.cs`)
- Decompiled Terraria `WorldItem.cs`:
  - `https://github.com/sesky4/terraria/blob/f25f32b1fa18252afd269d27f3beab588622edb0/decompiled/Terraria/Terraria/WorldItem.cs`
  - `https://github.com/11NU0/Terraria-1.4.5.8-decomp-recomp/blob/a9cc280d9e8c5319e0114314ecbba4bf4f65b8da/_src/Terraria/WorldItem.cs`
- Test harness: `/data/local/tmp/opencode/bl-csharp-src/tools/tests/` (`build-cs.sh`, `run-cs.sh`, `lib.sh`, `csdraw`, `cspickup`)

Catatan: source decomp di atas adalah source Terraria PC, bukan binary Android. API `Terraria.WorldItem` di BunnyLoader cocok dengan field/fungsi source tersebut, tetapi perilaku binary Android tetap harus dibuktikan lewat test runtime.

## 0. Ringkasan eksekutif

- `WorldItem.New(Item)` adalah wrapper konstruktor native, bukan spawn dan bukan registrasi.
- Tidak ada API `WorldItem.Register` atau `Main.item.Add`. Registrasi ke dunia dilakukan dengan menulis object ke array `Main.item[slot]`.
- `WorldItem.active` read-only dan dihitung dari `inner.type != 0`; tidak ada `SetActive`.
- `WorldItem.New(clone)` dengan `clone.type > 0` sudah menghasilkan object aktif, tetapi konstruktor tidak mengisi `position`, `velocity`, dan `whoAmI`.
- `Main.item[slot] = world` adalah kandidat jalur registrasi paling kecil. Di C#, `Main.item` adalah `GameArray<WorldItem>` dan indexer-nya mengembalikan `ref T` ke memory native, jadi assignment menulis pointer ke slot tersebut.
- Jalur manual ini **tidak memanggil** `Item.NewItem`, sehingga `ModItem.OnSpawn`/`GlobalItem.OnSpawn`, `ApplySpawnOwnership`, dan `FindOwner` tidak berjalan.
- Di single-player, jangan panggil `FindOwner`; source memiliki assert `Main.netMode != 0`.
- Test paling kecil harus dua fase:
  1. construct + inspect tanpa memasukkan ke `Main.item`;
  2. satu kali insertion ke slot bebas + cek draw + cek pickup + cek data `ModItem`.
- Kalau fase 1 menunjukkan `active == false`, atau data `ModItem` hilang, jalur manual tidak aman. Jangan lanjut ke implementasi Magic Storage.

## 1. Bukti API dan source

### 1.1 API BunnyLoader

Entry yang relevan di API dump `Terraria.WorldItem`:

| Member | Jenis | Keterangan |
|---|---|---|
| `WorldItem New(Item item)` | static method | membuat object native dari `Item` |
| `bool active` | read-only property | tidak ada setter |
| `ref Item inner` | property | item di dalam world item |
| `ref int whoAmI` | property | index slot, bisa di-set |
| `ref Vector2 position` | property | posisi top-left, tidak diisi ctor |
| `ref Vector2 velocity` | property | velocity, tidak diisi ctor |
| `ref int width`, `ref int height` | property | ukuran |
| `ref int playerIndexTheItemIsReservedFor` | property | ownership/reservation |
| `ref int grabDelayTime`, `ref int grabDelayPlayer` | property | delay pickup |
| `ref int timeSinceItemSpawned` | property | umur item |
| `ref bool newAndShiny` | property | efek visual spawn |

`Terraria.Main` juga menyediakan:

- `ref GameArray<WorldItem> item`
- `ref GameArray<int> timeItemSlotCannotBeReusedFor`

### 1.2 IL wrapper `WorldItem.New(Item)`

Generated wrapper `Terraria.WorldItem.g.cs` di `BunnyLoader.dll` menunjukkan `New(Item)`:

- resolve native method `void .ctor(Item item)`;
- membuat object native;
- membungkus pointer native menjadi `Terraria.WorldItem`.

Artinya `New(Item)` hanya memanggil konstruktor. Tidak ada loop pencarian slot, tidak ada penulisan ke `Main.item`, dan tidak ada spawn hook.

### 1.3 Perilaku konstruktor dan update

Dari decompiled `WorldItem.cs`:

| Bukti | Lokasi | Arti |
|---|---|---|
| `public bool active => type != 0;` | line 46 | aktif ditentukan dari `inner.type`, bukan field terpisah |
| `WorldItem(Item item)` | lines 134-140 | mengisi `inner`, `newAndShiny`, `width/height = 16`, dan owner SP |
| `inner = item;` | line 136 | object memakai `Item` yang sama, bukan clone baru |
| `width = (height = 16);` | line 138 | ukuran sudah diinisialisasi |
| `playerIndexTheItemIsReservedFor = ((Main.netMode == 0) ? Main.myPlayer : 255);` | line 139 | owner SP sudah benar |
| `public void UpdateItem(int i)` | line 343 | update native per slot |
| `whoAmI = i;` | line 345 | `whoAmI` diisi tiap tick oleh update native |
| `public void FindOwner(bool forceAssignToServer = false)` | line 188 | ownership multiplayer |
| `Invariant.Assert(Main.netMode != 0, "FindOwner in singleplayer");` | line 190 | **jangan panggil di SP** |

Konstruktor **tidak** mengisi:

- `whoAmI`
- `position`
- `velocity`
- `oldPosition` / `oldVelocity`
- `timeSinceItemSpawned` (default 0)
- `grabDelayTime` / `grabDelayPlayer` (default 0)

`grabDelayTime` default 0 berarti item bisa langsung di-pickup. Kalau test ingin melihat draw dulu, spawn agak jauh dari player atau set delay secara eksplisit.

### 1.4 Registrasi ke `Main.item`

Di BunnyLoader:

- `Main.item` adalah `GameArray<WorldItem>`.
- Indexer `GameArray<T>` mengembalikan `ref T` ke memory native (`Interop/GameTypes.cs:92-99`).
- Assignment `Main.item[slot] = world` menulis wrapper pointer ke slot native tersebut.

Tidak ada fungsi registrasi lain yang ditemukan. Namun, apakah loop update native Android menerima object hasil `WorldItem.New` + assignment adalah hal yang harus dibuktikan runtime. Test ini dibuat untuk menjawab tepat pertanyaan itu.

### 1.5 Clone data `ModItem`

Dari `Terraria/ModLoader/IO/ItemIO.cs`:

- `ItemIO.Save(Item)` menulis `mod`, `name`, `data`, prefix, stack, dan `fav` (lines 7-35).
- `ItemIO.Load(TagCompound)` membuat `Item` baru, memanggil `SetDefaults`, lalu `LoadData` (lines 38-59).
- `ItemIO.Save` memakai `ItemLoader.SavedText`, yang memanggil `ModItem.SaveData` dan `GlobalItem.SaveData` (`ItemLoader.cs:611-627`).
- `ItemIO.Load` memakai `ItemLoader.LoadText`, yang memanggil `ModItem.LoadData` dan `GlobalItem.LoadData` (`ItemLoader.cs:630-645`).

Jadi clone `ItemIO.Load(ItemIO.Save(original))` cocok untuk test ini, asalkan `ProbeItem` meng-override `SaveData`/`LoadData`.

### 1.6 Spawn hook yang dilewati

`ItemSpawnHooks` hanya terpasang pada native `Item.NewItem` (`ItemSpawnHooks.cs:17-44`). Hook tersebut memanggil:

- `ModItem.OnSpawn`
- `GlobalItem.OnSpawn`

Jalur manual `WorldItem.New` + `Main.item[slot] = world` tidak memanggil keduanya. Ini bukan bug test, tetapi perbedaan semantik yang harus dicatat.

`ModItem.Update` dan `ModItem.PostUpdate` tetap bisa berjalan karena terpasang pada `WorldItem.MoveInWorld` dan `WorldItem.UpdateItem` (`ItemWorldHooks.cs:61-114`).

## 2. Field yang harus diisi

| Field | Setelah `WorldItem.New(clone)` | Aksi |
|---|---|---|
| `inner` | terisi clone | tidak perlu |
| `type` | dari clone | tidak perlu |
| `stack` | dari clone | tidak perlu |
| `prefix` | dari clone | tidak perlu |
| data `ModItem` | harus ikut clone | cek, jangan asumsi |
| `active` | true kalau `type != 0` | tidak bisa di-set |
| `width/height` | 16 | tidak perlu |
| `playerIndexTheItemIsReservedFor` | `Main.myPlayer` di SP | cek `Main.netMode == 0` |
| `newAndShiny` | true | tidak perlu |
| `whoAmI` | belum | set ke slot; update native juga akan menimpanya |
| `position` | belum | wajib set |
| `velocity` | belum | set `Vector2.Zero` |
| `oldPosition` | belum | opsional, set untuk visual |
| `grabDelayTime` | 0 | biarkan 0 untuk pickup cepat |
| `timeSinceItemSpawned` | 0 | biarkan |

Slot bebas harus dicek dengan dua kondisi:

```csharp
!Main.item[i].active && Main.timeItemSlotCannotBeReusedFor[i] == 0
```

Jangan memilih slot hanya karena `!active` kalau slot masih dalam cooldown. Jangan menimpa slot aktif.

## 3. Prosedur test paling kecil

Test tidak boleh menyentuh project `magicstorageadaptation`. Buat mod test sementara di luar repo target, misalnya:

```text
/data/local/tmp/opencode/worlditemnew/
  manifest.json
  Content/Items/ProbeItem.png
  src/WorldItemNew.csproj
  src/WorldItemNew.cs
  src/ProbeItem.cs
```

Gunakan pola `csdraw`/`cspickup`:

- `Mod.Load()` hook `On_Player.Update`.
- Jalankan hanya untuk `i == Main.myPlayer`.
- Reset state saat `Main.gameMenu`.
- Selesaikan dengan log `worlditemnew END pass=N fail=M`.

### 3.1 Item probe

```csharp
public sealed class ProbeItem : ModItem
{
    public int Marker;
    public static int SpawnCalls;
    public static int DrawCalls;
    public static int LastDrawIndex = -1;

    public override void SetDefaults()
    {
        Item.width = 16;
        Item.height = 16;
        Item.maxStack = 1; // penting: cegah merge di world
    }

    public override void SaveData(TagCompound tag) => tag["marker"] = Marker;
    public override void LoadData(TagCompound tag) => Marker = tag.GetInt("marker");

    public override void OnSpawn(WorldItem item, IEntitySource source) => SpawnCalls++;

    public override bool PreDrawInWorld(
        SpriteBatch spriteBatch,
        Color lightColor,
        Color alphaColor,
        ref float rotation,
        ref float scale,
        int whoAmI)
    {
        DrawCalls++;
        LastDrawIndex = whoAmI;
        return true;
    }
}
```

`maxStack = 1` membuat `TryCombiningIntoNearbyItems` tidak bisa menggabungkan item karena `stack >= maxStack` (source `WorldItem.cs:167`). Ini mengurangi variabel saat test.

### 3.2 Fase 1: construct tanpa insertion

Jalankan setelah world masuk:

```csharp
Report("single-player", Main.netMode == 0, $"netMode={Main.netMode}");

Item original = Item.New();
original.SetDefaults(ModContent.ItemType<ProbeItem>(), default);
((ProbeItem)original.ModItem!).Marker = 0x5A5A;

Item clone = ItemIO.Load(ItemIO.Save(original));

Report("clone type", clone.type == original.type, ...);
Report("clone stack", clone.stack == 1, ...);
Report("clone marker", ((ProbeItem)clone.ModItem!).Marker == 0x5A5A, ...);

WorldItem world = WorldItem.New(clone);

Report("active dari type", world.active, $"active={world.active} type={world.type}");
Report("inner memakai clone yang sama", world.inner.Pointer == clone.Pointer, ...);
Report("data ModItem ada", ((ProbeItem)world.inner.ModItem!).Marker == 0x5A5A, ...);
Report("width/height", world.width == 16 && world.height == 16, ...);
Report("owner SP", world.playerIndexTheItemIsReservedFor == Main.myPlayer, ...);

bool registered = false;
for (int i = 0; i < Main.item.Length; i++)
    if (Main.item[i].inner.Pointer == world.inner.Pointer)
        registered = true;

Report("New tidak mendaftarkan ke Main.item", !registered, ...);
```

Kalau `world.active` false padahal `clone.type > 0`, hentikan test. Itu berarti asumsi ctor Android tidak berlaku.

### 3.3 Fase 2: insertion ke slot bebas

```csharp
int slot = -1;
for (int i = 0; i < Main.item.Length; i++)
{
    if (i >= Main.timeItemSlotCannotBeReusedFor.Length)
        break;

    if (!Main.item[i].active && Main.timeItemSlotCannotBeReusedFor[i] == 0)
    {
        slot = i;
        break;
    }
}

if (slot < 0)
{
    Report("slot bebas", false, "tidak ada slot bebas");
    return;
}

world.whoAmI = slot;
world.position = Main.player[Main.myPlayer].Center + new Vector2(4 * 16, 0);
world.velocity = Vector2.Zero;
world.oldPosition = world.position; // opsional

Main.item[slot] = world;

Report("slot aktif", Main.item[slot].active, ...);
Report("slot menunjuk object yang sama",
    Main.item[slot].inner.Pointer == clone.Pointer, ...);
Report("posisi terisi", Main.item[slot].position == world.position, ...);
```

Setelah beberapa tick:

```csharp
Report("whoAmI terisi", Main.item[slot].whoAmI == slot, ...);
Report("item digambar",
    ProbeItem.DrawCalls > 0 && ProbeItem.LastDrawIndex == slot,
    $"draw={ProbeItem.DrawCalls} index={ProbeItem.LastDrawIndex} slot={slot}");
```

Draw hook dipakai seperti test `csdraw` (`csdraw/src/Checks.cs:78-81`).

### 3.4 Fase 3: pickup dan data

Pastikan inventory player kosong. Lalu dekatkan item:

```csharp
Main.item[slot].position = Main.player[Main.myPlayer].Center;
Main.item[slot].velocity = Vector2.Zero;
```

Tunggu sampai `Main.item[slot].active == false`, lalu cari item di inventory:

```csharp
Report("item ter-pickup", !Main.item[slot].active, ...);

int found = -1;
for (int i = 0; i < 50; i++)
    if (player.inventory[i].type == ModContent.ItemType<ProbeItem>())
        found = i;

Report("masuk inventory", found >= 0, ...);
Report("data ModItem selamat setelah pickup",
    found >= 0 && ((ProbeItem)player.inventory[found].ModItem!).Marker == 0x5A5A, ...);
```

Di source `Player.GetItem_FillEmptyInventorySlot`, inventory kosong menerima seluruh `Item` (`inventory[i] = returnItem`), jadi data mod seharusnya ikut. Test tetap perlu membuktikannya.

`OnSpawn` bisa dicatat terpisah:

```csharp
Report("OnSpawn tidak terpanggil lewat jalur manual",
    ProbeItem.SpawnCalls == 0, $"calls={ProbeItem.SpawnCalls}");
```

### 3.5 Cleanup

- Kalau item masih aktif: `Main.item[slot].TurnToAir()`.
- Hapus `ProbeItem` dari inventory test.
- Jangan simpan world setelah test.

## 4. Build dan run

Prasyarat harness:

- .NET 10 SDK.
- APK BunnyLoader terpasang.
- World dan character test sudah ada di urutan pertama.
- Device/emulator terhubung lewat `adb`.
- Satu test dijalankan pada satu waktu.

Build project test sementara:

```bash
dotnet build /data/local/tmp/opencode/worlditemnew/src/WorldItemNew.csproj -c Release
```

`csproj` bisa memakai `ProjectReference` ke:

```text
/data/local/tmp/opencode/bl-csharp-src/app/src/main/csharp/BunnyLoader/BunnyLoader.csproj
```

dengan `Private="false"` dan `OutDir` ke root folder test.

Jalankan lewat fungsi harness tanpa mengubah folder `tools/tests`:

```bash
cd /data/local/tmp/opencode/bl-csharp-src
source tools/tests/lib.sh

dev=127.0.0.1:16384
prepare "$dev" 1 /data/local/tmp/opencode/worlditemnew csenv
launch "$dev"
wait_mods "$dev" && enter_single "$dev" && wait_end "$dev" worlditemnew 180
results "$dev" worlditemnew
```

`sumber` harness:

- build memakai `dotnet build` (`tools/tests/build-cs.sh:11-14`)
- default device `127.0.0.1:16384`, lalu masuk single-player (`tools/tests/run-cs.sh:4-14`)
- `prepare` push pack dan `csauto`, `wait_end` menunggu log `worlditemnew END` (`tools/tests/lib.sh:49-76`, `183-195`)

Alternatif yang lebih singkat, kalau boleh menaruh folder test baru di harness:

```bash
bash tools/tests/build-cs.sh worlditemnew
bash tools/tests/run-cs.sh worlditemnew
```

Cara ini menambah folder di `tools/tests/`, bukan mengubah project Magic Storage.

## 5. Kriteria lulus

Test dianggap lulus kalau semua ini benar:

1. clone `ItemIO.Save`/`Load` mempertahankan `type`, `stack`, `prefix`, dan marker `ModItem`;
2. `WorldItem.New(clone)` menghasilkan `active == true`;
3. `inner` masih menunjuk item yang sama atau setidaknya data `ModItem` masih ada;
4. `WorldItem.New` tidak mendaftarkan object ke `Main.item`;
5. ada slot yang `!active` dan cooldown 0;
6. setelah `Main.item[slot] = world`, slot aktif dan menunjuk object yang sama;
7. `whoAmI` menjadi slot setelah update;
8. `PreDrawInWorld` dipanggil dengan index slot yang benar;
9. item bisa di-pickup;
10. item masuk inventory dengan marker `ModItem` yang sama.

Kalau salah satu gagal:

- `active == false`: jalur manual tidak valid; jangan pakai.
- tidak muncul/di-pickup: cek `whoAmI`, `position`, `velocity`, dan apakah `Main.item` assignment diterima binary Android.
- data hilang setelah `WorldItem.New`: ctor tidak memakai item yang sama; jalur manual tidak aman untuk item ber-data.
- data hilang setelah pickup: cek merge inventory; test ini memakai `maxStack = 1` dan inventory kosong untuk menghindarinya.
- `OnSpawn` tidak terpanggil: perbedaan semantik dari `Item.NewItem`; kalau Magic Storage membutuhkannya, jalur manual bukan pengganti yang setara.

## 6. Kesimpulan

`WorldItem.New(Item)` layak diuji sebagai jalur spawn manual paling kecil karena:

- object aktif diturunkan dari `type`, bukan field yang perlu di-set;
- ctor sudah mengisi `inner`, ukuran, dan owner SP;
- `Main.item` adalah array native yang bisa ditulis lewat indexer `ref`;
- `UpdateItem` mengisi `whoAmI` setiap tick.

Tetapi ada tiga hal yang tidak boleh diasumsikan:

- binary Android harus benar-benar menerima object hasil `WorldItem.New` di `Main.item`;
- `position`/`velocity` wajib diisi karena ctor tidak mengisinya;
- jalur manual melewati `OnSpawn` dan ownership hook, jadi belum tentu ekuivalen dengan `Item.NewItem`.

Test runtime di atas adalah bukti minimum yang diperlukan sebelum jalur ini dipakai di port Magic Storage.
