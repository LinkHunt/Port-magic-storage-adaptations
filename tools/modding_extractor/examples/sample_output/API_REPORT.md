# API Report

Dibuat oleh Modding API Extractor 1.0.0 pada 2026-12-09T04:43:57+00:00

- Input: `examples/contoh.bl` (bl)
- Analisis statis saja: kode mod **tidak dijalankan**, input **tidak diubah**.
- Confidence: HIGH = struktur sintaks/metadata langsung, MEDIUM = pola kuat, LOW = regex/teks (dugaan).
- Semua entri adalah *penggunaan/deklarasi di mod*, bukan bukti bahwa API ada di BunnyLoader (lihat bagian Compatibility).

## Manifest

`manifest.json`

| Field | Nilai | Key sumber | Baris |
|---|---|---|---|
| uid | a1b2c3 | uid | 2 |
| id | ExampleMod | id | 3 |
| name | Example Mod | name | 4 |
| version | 1.2.0 | version | 5 |
| bunnyloader_version | 0.5.13 | bunnyLoaderVersion | 6 |
| terraria_version | 1.4.4.9 | terrariaVersion | 7 |
| author | tester | author | 8 |
| description | NOT AVAILABLE | - | - |

Field tidak dikenal: `customField.foo`

## Struktur

5 file, 3 folder, 2511 byte. Per kategori: {'csharp': 2, 'asset': 1, 'config': 2}

## Class (4)

| Tipe | Jenis | Flag | Base | Lokasi |
|---|---|---|---|---|
| ExampleMod.Items.ExampleSword | class | - | ModItem | Items/ExampleSword.cs:9 |
| ExampleMod.Items.BaseThing | class | abstract | ModItem | Items/ExampleSword.cs:39 |
| ExampleMod.Systems.ExampleSystem | class | - | ModSystem | Systems/ExampleSystem.cs:8 |
| ExampleMod.Systems.Ext | class | static | - | Systems/ExampleSystem.cs:33 |

## Hooks

Ringkasan: {'detour_hook': 1, 'event_subscription': 2, 'detour_unhook': 1, 'event_declaration': 1, 'delegate_declaration': 1, 'override': 9, 'event_handler_method': 1, 'possible_hook_by_name': 2}

### Item (5)

**Terverifikasi sintaks (HIGH)**

| Jenis | Nama | Conf | Lokasi | Bukti |
|---|---|---|---|---|
| override | SetStaticDefaults | HIGH | Items/ExampleSword.cs:11 | public override void SetStaticDefaults() |
| override | SetDefaults | HIGH | Items/ExampleSword.cs:17 | public override void SetDefaults() |
| override | ModifyTooltips | HIGH | Items/ExampleSword.cs:25 | public override void ModifyTooltips(System.Collections.Generic.List<TooltipLine> tooltips) |
| override | AddRecipes | HIGH | Items/ExampleSword.cs:30 | public override void AddRecipes() |

**Dugaan (MEDIUM/LOW)**

| Jenis | Nama | Conf | Lokasi | Bukti |
|---|---|---|---|---|
| possible_hook_by_name | OnHitHelper | LOW | Items/ExampleSword.cs:35 | void OnHitHelper(Player player) |

### Network (1)

**Terverifikasi sintaks (HIGH)**

| Jenis | Nama | Conf | Lokasi | Bukti |
|---|---|---|---|---|
| override | NetSend | HIGH | Systems/ExampleSystem.cs:26 | public override void NetSend(System.IO.BinaryWriter w) |

### Player (2)

**Dugaan (MEDIUM/LOW)**

| Jenis | Nama | Conf | Lokasi | Bukti |
|---|---|---|---|---|
| detour_hook | On.Terraria.Player.Update | MEDIUM | Systems/ExampleSystem.cs:15 | On.Terraria.Player.Update += Player_Update; |
| detour_unhook | On.Terraria.Player.Update | MEDIUM | Systems/ExampleSystem.cs:20 | public override void Unload() { On.Terraria.Player.Update -= Player_Update; } |

### System (8)

**Terverifikasi sintaks (HIGH)**

| Jenis | Nama | Conf | Lokasi | Bukti |
|---|---|---|---|---|
| event_declaration | Changed | HIGH | Systems/ExampleSystem.cs:10 | public System.Action Changed |
| delegate_declaration | Hnd | HIGH | Systems/ExampleSystem.cs:11 | public void Hnd |
| override | Load | HIGH | Systems/ExampleSystem.cs:13 | public override void Load() |
| override | Unload | HIGH | Systems/ExampleSystem.cs:20 | public override void Unload() |

**Dugaan (MEDIUM/LOW)**

| Jenis | Nama | Conf | Lokasi | Bukti |
|---|---|---|---|---|
| event_subscription | Main.OnTickForThirdPartySoftwareOnly | MEDIUM | Systems/ExampleSystem.cs:16 | Main.OnTickForThirdPartySoftwareOnly += () => { }; |
| event_subscription | Changed | MEDIUM | Systems/ExampleSystem.cs:17 | Changed += OnChanged; |
| event_handler_method | OnChanged | MEDIUM | Systems/ExampleSystem.cs:29 | void OnChanged() |
| possible_hook_by_name | UpdateStuff | LOW | Systems/ExampleSystem.cs:30 | void UpdateStuff() |

### UI (1)

**Terverifikasi sintaks (HIGH)**

| Jenis | Nama | Conf | Lokasi | Bukti |
|---|---|---|---|---|
| override | ModifyInterfaceLayers | HIGH | Systems/ExampleSystem.cs:24 | public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers) |

### World (1)

**Terverifikasi sintaks (HIGH)**

| Jenis | Nama | Conf | Lokasi | Bukti |
|---|---|---|---|---|
| override | SaveWorldData | HIGH | Systems/ExampleSystem.cs:22 | public override void SaveWorldData(Terraria.ModLoader.IO.TagCompound tag) |

## Registrasi

### recipe_registration (1)

| Conf | Lokasi | Bukti |
|---|---|---|
| MEDIUM | Items/ExampleSword.cs:32 | CreateRecipe().AddIngredient(ItemID.IronBar, 5).AddTile(TileID.Anvils).Register(); |

### register_call_no_args (resep/konten) (1)

| Conf | Lokasi | Bukti |
|---|---|---|
| MEDIUM | Items/ExampleSword.cs:32 | CreateRecipe().AddIngredient(ItemID.IronBar, 5).AddTile(TileID.Anvils).Register(); |

### registration_attribute (1)

| Conf | Lokasi | Bukti |
|---|---|---|
| HIGH | Items/ExampleSword.cs:39 | [Autoload] BaseThing |

### Content class

Turunan tipe konten BUKAN otomatis teregistrasi; lihat registration_status.

| Class | Base | Status registrasi | Dirujuk di |
|---|---|---|---|
| ExampleMod.Systems.ExampleSystem | ModSystem | UNKNOWN - registrasi tidak diverifikasi (turunan ModType BUKAN otomatis teregistrasi) | - |
| ExampleMod.Items.ExampleSword | ModItem | UNKNOWN - registrasi tidak diverifikasi (turunan ModType BUKAN otomatis teregistrasi) | - |
| ExampleMod.Items.BaseThing | ModItem | abstract - tidak bisa diregistrasi langsung (kemungkinan kelas dasar) | - |

## Lifecycle

### Item

| Method | Class | Jenis | Conf | Lokasi |
|---|---|---|---|---|
| SetStaticDefaults | ExampleMod.Items.ExampleSword | override | HIGH | Items/ExampleSword.cs:11 |
| SetDefaults | ExampleMod.Items.ExampleSword | override | HIGH | Items/ExampleSword.cs:17 |
| AddRecipes | ExampleMod.Items.ExampleSword | override | HIGH | Items/ExampleSword.cs:30 |

### System

| Method | Class | Jenis | Conf | Lokasi |
|---|---|---|---|---|
| Load | ExampleMod.Systems.ExampleSystem | override | HIGH | Systems/ExampleSystem.cs:13 |
| Unload | ExampleMod.Systems.ExampleSystem | override | HIGH | Systems/ExampleSystem.cs:20 |
| SaveWorldData | ExampleMod.Systems.ExampleSystem | override | HIGH | Systems/ExampleSystem.cs:22 |
| ModifyInterfaceLayers | ExampleMod.Systems.ExampleSystem | override | HIGH | Systems/ExampleSystem.cs:24 |
| NetSend | ExampleMod.Systems.ExampleSystem | override | HIGH | Systems/ExampleSystem.cs:26 |

## API Usage

31 kemunculan, 28 API unik. Per jenis: {'type_reference': 7, 'member_access': 12, 'invocation': 5, 'unqualified_call': 2, 'constructor_call': 1, 'inheritance': 3, 'extension_method_definition': 1}

| API | Jenis | Jumlah | Conf | Signature | Pertama |
|---|---|---|---|---|---|
| ModItem | inheritance | 2 | HIGH | UNKNOWN | Items/ExampleSword.cs:9 |
| On.Terraria.Player.Update | member_access | 2 | MEDIUM | UNKNOWN | Systems/ExampleSystem.cs:15 |
| Player | type_reference | 2 | LOW | UNKNOWN | Systems/ExampleSystem.cs:28 |
| Action | type_reference | 1 | LOW | UNKNOWN | Systems/ExampleSystem.cs:28 |
| CreateRecipe | unqualified_call | 1 | LOW | UNKNOWN | Items/ExampleSword.cs:32 |
| DamageClass.Melee | member_access | 1 | MEDIUM | UNKNOWN | Items/ExampleSword.cs:20 |
| Double | extension_method_definition | 1 | HIGH | UNKNOWN | Systems/ExampleSystem.cs:35 |
| Item.DamageType | member_access | 1 | MEDIUM | UNKNOWN | Items/ExampleSword.cs:20 |
| Item.ResearchUnlockCount | member_access | 1 | MEDIUM | UNKNOWN | Items/ExampleSword.cs:14 |
| Item.damage | member_access | 1 | MEDIUM | UNKNOWN | Items/ExampleSword.cs:19 |
| Item.rare | member_access | 1 | MEDIUM | UNKNOWN | Items/ExampleSword.cs:21 |
| ItemID.IronBar | member_access | 1 | MEDIUM | UNKNOWN | Items/ExampleSword.cs:32 |
| ItemRarityID.Blue | member_access | 1 | MEDIUM | UNKNOWN | Items/ExampleSword.cs:21 |
| List | type_reference | 1 | LOW | UNKNOWN | Systems/ExampleSystem.cs:24 |
| Main.NewText | invocation | 1 | MEDIUM | UNKNOWN | Systems/ExampleSystem.cs:30 |
| Main.OnTickForThirdPartySoftwareOnly | member_access | 1 | MEDIUM | UNKNOWN | Systems/ExampleSystem.cs:16 |
| Mod.Logger.Info | invocation | 1 | MEDIUM | UNKNOWN | Systems/ExampleSystem.cs:30 |
| ModSystem | inheritance | 1 | HIGH | UNKNOWN | Systems/ExampleSystem.cs:8 |
| System.Collections.Generic.List | type_reference | 1 | LOW | UNKNOWN | Items/ExampleSword.cs:25 |
| System.IO.BinaryWriter | type_reference | 1 | LOW | UNKNOWN | Systems/ExampleSystem.cs:26 |
| Terraria.ModLoader.IO.TagCompound | type_reference | 1 | LOW | UNKNOWN | Systems/ExampleSystem.cs:22 |
| TileID.Anvils | member_access | 1 | MEDIUM | UNKNOWN | Items/ExampleSword.cs:32 |
| TooltipLine | constructor_call | 1 | MEDIUM | UNKNOWN | Items/ExampleSword.cs:27 |
| layers.Clear | invocation | 1 | LOW | UNKNOWN | Systems/ExampleSystem.cs:24 |
| orig | unqualified_call | 1 | LOW | UNKNOWN | Systems/ExampleSystem.cs:28 |
| player.statLife | member_access | 1 | LOW | UNKNOWN | Items/ExampleSword.cs:35 |
| tooltips.Add | invocation | 1 | LOW | UNKNOWN | Items/ExampleSword.cs:27 |
| w.Write | invocation | 1 | LOW | UNKNOWN | Systems/ExampleSystem.cs:26 |

_Daftar lengkap ada di api_usage.json._

## Dependency

- Dari manifest: 1 kelompok
- Referensi build/csproj: 0
- Namespace eksternal (dugaan): `Newtonsoft.Json`
- Library pihak ketiga dari DLL (dugaan): -

## DLL

NOT AVAILABLE (tidak ada .dll di input)


## Compatibility

Referensi: `examples/api_ref`

MATCH 5 | POSSIBLE MISMATCH 4 | MISSING 0 | UNKNOWN 16 (dikecualikan: 3 lokal/definisi)

| API | Status | Conf | Alasan |
|---|---|---|---|
| Item.DamageType | POSSIBLE MISMATCH | MEDIUM | tipe 'Item' ada di referensi tetapi member 'DamageType' tidak ditemukan di tipe/base-nya |
| Item.ResearchUnlockCount | POSSIBLE MISMATCH | MEDIUM | tipe 'Item' ada di referensi tetapi member 'ResearchUnlockCount' tidak ditemukan di tipe/base-nya |
| Item.rare | POSSIBLE MISMATCH | MEDIUM | tipe 'Item' ada di referensi tetapi member 'rare' tidak ditemukan di tipe/base-nya |
| Main.OnTickForThirdPartySoftwareOnly | POSSIBLE MISMATCH | MEDIUM | tipe 'Main' ada di referensi tetapi member 'OnTickForThirdPartySoftwareOnly' tidak ditemukan di tipe/base-nya |
| On.Terraria.Player.Update | UNKNOWN | LOW | tidak ditemukan di referensi; tidak cukup bukti untuk menyatakan MISSING |
| Player | UNKNOWN | LOW | tipe tidak ada di referensi yang diberikan; belum cukup untuk menyimpulkan MISSING |
| Action | UNKNOWN | LOW | tipe tidak ada di referensi yang diberikan; belum cukup untuk menyimpulkan MISSING |
| DamageClass.Melee | UNKNOWN | LOW | tidak ditemukan di referensi; tidak cukup bukti untuk menyatakan MISSING |
| ItemID.IronBar | UNKNOWN | LOW | tidak ditemukan di referensi; tidak cukup bukti untuk menyatakan MISSING |
| ItemRarityID.Blue | UNKNOWN | LOW | tidak ditemukan di referensi; tidak cukup bukti untuk menyatakan MISSING |
| List | UNKNOWN | LOW | tipe tidak ada di referensi yang diberikan; belum cukup untuk menyimpulkan MISSING |
| System.Collections.Generic.List | UNKNOWN | LOW | kemungkinan BCL .NET (bukan bagian API BunnyLoader) |
| System.IO.BinaryWriter | UNKNOWN | LOW | kemungkinan BCL .NET (bukan bagian API BunnyLoader) |
| Terraria.ModLoader.IO.TagCompound | UNKNOWN | LOW | tidak ditemukan di referensi; tidak cukup bukti untuk menyatakan MISSING |
| TileID.Anvils | UNKNOWN | LOW | tidak ditemukan di referensi; tidak cukup bukti untuk menyatakan MISSING |
| TooltipLine | UNKNOWN | LOW | tipe tidak ada di referensi yang diberikan; belum cukup untuk menyimpulkan MISSING |
| layers.Clear | UNKNOWN | LOW | tidak ditemukan di referensi; tidak cukup bukti untuk menyatakan MISSING |
| player.statLife | UNKNOWN | LOW | tidak ditemukan di referensi; tidak cukup bukti untuk menyatakan MISSING |
| tooltips.Add | UNKNOWN | LOW | tidak ditemukan di referensi; tidak cukup bukti untuk menyatakan MISSING |
| w.Write | UNKNOWN | LOW | tidak ditemukan di referensi; tidak cukup bukti untuk menyatakan MISSING |

Sumber pembanding: `ModApi.cs`

## Batasan

- Tidak ada AST C# penuh: parser adalah pemindai ringan; string interpolasi `$"{...}"` dan kode di blok `#if` ganda dapat terlewat/terhitung dobel.
- Property vs field tidak dapat dibedakan dari sintaks; ditandai `member_access`.
- Signature API eksternal selalu UNKNOWN kecuali dari referensi (--compare).
