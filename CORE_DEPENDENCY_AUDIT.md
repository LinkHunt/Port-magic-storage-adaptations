# Magic Storage 2025.7 - Core Dependency Audit (BunnyLoader)

Tanggal audit: 2026-12-11 (read-only, tanpa build/compile).

Sumber yang dibaca:

- Source asli Magic Storage 2025.7: `/storage/emulated/0/Download/SteamWorkshop/Mods/Magic Storage/Source - 2025.7/`
- BunnyLoader API dump: `/storage/emulated/0/Download/BunnyLoader-API/api.json`
- BunnyLoader C# source mirror: `/data/local/tmp/opencode/bl-csharp-src/app/src/main/csharp/BunnyLoader/`

Fokus audit: fitur core saja, yaitu Storage Heart, Storage Unit, Storage Connector, Storage Access (deposit/withdraw), Storage Crafting Interface, semua tier Storage Unit bawaan, item upgrade, dan resepnya.

Di luar scope: NPC, security/password, audit system, Shimmer/decrafting, integrasi mod lain, IL editing/MonoMod, chat tag, unloaded item, sistem dekoratif/opsional.

Status bukti: semua klaim API di bawah berasal dari API dump atau source mirror BunnyLoader yang benar-benar dibaca. Tidak ada compile/build yang dijalankan, jadi klasifikasi "compile blocker" adalah hasil audit source, bukan hasil compiler.

## 0. Ringkasan eksekutif

- Footprint core yang benar-benar perlu dibaca/diport: **13 file komponen (4.954 baris)**, **24 file item core (718 baris)**, **13 file tier (621 baris)**, plus subset sistem/player/root sekitar **2.500-3.000 baris**. UI asli (6.860 baris state + 3.646 baris elemen) sebaiknya **diganti UI minimal**, bukan diport.
- Save/load item storage **sudah aman secara desain**: `TEStorageUnit.SaveData/LoadData` memakai `ItemIO.Save/Load` ke `TagCompound` key `"Items"` (bukti: `Components/TEStorageUnit.cs:575-600`). BunnyLoader `ItemIO.Save/Load` juga memanggil `ModItem.SaveData/LoadData` lewat JSON, jadi data item mod (termasuk Storage Core) ikut tersimpan.
- Blocker runtime terbesar di save/load: **`Point16` ditulis langsung ke `TagCompound`**. `TEStorageComponent.SaveData` menulis `tag["center"] = _storageCenter` (`Components/TEStorageComponent.cs:388`) dan `LoadData` membaca `TryGet<Point16>` (`:398`). `Point16` bukan `TagSerializable`, jadi adaptasi wajib.
- Jalur single-player untuk deposit/withdraw memakai `Main.netMode == 0` dan tidak butuh networking. `NetHelper` tetap wajib karena dipanggil unconditional di komponen core (55 call site), tetapi cukup stub no-op dengan signature yang sama.
- Blocker kompatibilitas terbesar: `TileEntity.ByPosition/ByID` (di BL berupa `GameObject`, bukan dictionary typed), `ModTile.ItemType`, `PlayerInteractionAnchor.Set/Clear`, `Player.SetTalkNPC(int,bool)`, `Player.GetItem(int,Item,GetItemSettings)`, `Player.QuickSpawnItem(source,Item,int)`, `SoundEngine.PlaySound(ref ...)`, `Item.NewItem(IEntitySource,Vector2,Item,...)`, `EntitySource_TileEntity`, `RecipeGroup.recipeGroups/recipeGroupIDs/ValidItems/RegisterGroup/RecipeGroupID`, top-level `Sets`/`Sets.CountsAs*Source`, dan `SerousCommonLib` + `Ionic.Zlib`.
- Rekomendasi: port logika storage 1:1, buat adapter tipis untuk API mismatch, stub networking, dan tulis UI custom memakai subset `Terraria.UI` yang tersedia. UI asli hanya jadi referensi perilaku.

## 1. File wajib

Legenda aksi:

- **Port**: logika bisa dipindah hampir langsung.
- **Adapt**: logika sama, API harus diganti/adapter.
- **Replace**: perilaku dipertahankan, implementasi ditulis ulang.
- **Reference**: dibaca untuk perilaku, tidak diport.

### 1.1 Komponen tile entity (wajib, 13 file, 4.954 baris)

| File | Baris | Peran | Aksi |
|---|---:|---|---|
| `Components/TEStorageComponent.cs` | 436 | Base tile entity semua komponen; simpan center, network, refresh | Adapt |
| `Components/TEStorageCenter.cs` | 911 | Graph komponen, linked access, resolve network | Adapt |
| `Components/TEStorageHeart.cs` | 1.297 | Operasi storage, deposit/withdraw, save/load heart | Adapt (trim) |
| `Components/TEStorageUnit.cs` | 792 | Isi storage, capacity, insert/withdraw, save/load | Adapt (trim) |
| `Components/TEAbstractStorageUnit.cs` | 86 | Base unit; simpan center X/Y | Port |
| `Components/TEStorageAccess.cs` | 16 | Marker tile entity access | Port |
| `Components/TECraftingAccess.cs` | 355 | 45 slot station crafting, save/load | Adapt |
| `Components/StorageComponent.cs` | 202 | Base `ModTile` semua komponen | Adapt |
| `Components/StorageHeart.cs` | 105 | Tile heart; right-click, mouseover | Adapt |
| `Components/StorageUnit.cs` | 265 | Tile unit; frame tier, drop, mouseover | Adapt |
| `Components/StorageConnector.cs` | 174 | Tile connector; network link | Adapt |
| `Components/StorageAccess.cs` | 204 | Tile access; buka UI, interaksi | Adapt |
| `Components/CraftingAccess.cs` | 111 | Tile crafting access; buka UI | Adapt |

Catatan:

- `TEStorageHeart` dan `TEStorageCenter` berisi banyak kode multiplayer/security/audit. Yang wajib hanya jalur single-player: `DepositItem`, `TryDeposit`, `Withdraw`, `TryWithdraw`, `HasItem`, `GetStoredItems`, `GetStorageUnits`, `CompactCoins`, dan `SaveData/LoadData` versi core. Untuk graph komponen, pakai `TEStorageCenter.ComponentManager` (`Link`, `Unlink`, `GetStorageHeart`, `GetStorageUnitEntities`, `GetStorageAccessEntities`, `GetCraftingAccessEntities`) dan `ResetAndSearch`.
- `TEStorageUnit` memakai `StorageAggregator` (CrossMod) untuk aturan stacking. Ganti dengan helper lokal berbasis `Item.CanStack` + perbandingan `ItemIO.Save`/`ModItem.SaveData`, karena `StorageAggregator` asli bergantung pada `LoaderUtils.HasOverride` dan unloaded item (di luar scope).
- `TEStorageAccess` hanya marker; jangan buang, karena `TEStorageCenter` membedakan tipe komponen lewat tipe ini.

### 1.2 Item core (wajib, 24 file, 718 baris)

| Kelompok | File | Baris total | Aksi |
|---|---|---:|---|
| Base | `Items/BaseStorageUnitItem.cs` | 49 | Adapt |
| Base | `Items/BaseStorageUpgradeItem.cs` | 46 | Adapt |
| Unit | `Items/StorageUnit.cs`, `StorageUnitEmpty.cs`, `StorageUnitTiny.cs`, `StorageUnitDemonite.cs`, `StorageUnitCrimtane.cs`, `StorageUnitHellstone.cs`, `StorageUnitHallowed.cs`, `StorageUnitBlueChlorophyte.cs`, `StorageUnitLuminite.cs`, `StorageUnitTerra.cs` | 34 + (9 x 23) = 241 | Adapt |
| Upgrade | `Items/UpgradeDemonite.cs`, `UpgradeCrimtane.cs`, `UpgradeHellstone.cs`, `UpgradeHallowed.cs`, `UpgradeBlueChlorophyte.cs`, `UpgradeLuminite.cs`, `UpgradeTerra.cs` | 184 | Adapt |
| Komponen/akses | `Items/StorageComponent.cs`, `StorageHeart.cs`, `StorageConnector.cs`, `StorageAccess.cs`, `CraftingAccess.cs` | 198 | Adapt |

Total 24 file, 718 baris.

Catatan penting:

- Semua resep core memakai `AddRecipeGroup`, `AddIngredient`, `AddTile`, `AddCondition`, dan `AddDecraftCondition`. Signature tersebut tersedia di BunnyLoader (lihat bagian 3).
- `StorageComponent` dan `StorageConnector` memakai `RecipeGroupID.Wood` / `RecipeGroupID.IronBar`; di BunnyLoader harus diganti `Terraria.ID.RecipeGroups.Wood` / `IronBar`.
- `CraftingAccess` memakai `Sets.ShimmerTransformToItem`; ganti `TileID.Sets.ShimmerTransformToItem`, dan baris Decrafting/Shimmer harus dibuang karena di luar scope.
- `StorageUnit` memakai `AnyChest` + `AnySilverBar`; `UpgradeTerra` memakai `AnyDiamond`; `StorageHeart`, `StorageAccess`, dan `CraftingAccess` juga memakai `AnyDiamond`. `AnyDiamond` asli berisi Diamond (182) dan ShadowDiamond. ShadowDiamond adalah item Magic Storage; lihat 1.4.
- `UpgradeTerra` memakai `RadiantJewel`; item ini wajib kalau resep Terra ingin 1:1. `RadiantJewel` bukan bagian storage, tapi dependency resep core.

### 1.3 Tier definitions (wajib, 13 file, 621 baris)

| File | Baris | Peran |
|---|---:|---|
| `CrossMod/Storage/StorageUnitTier.cs` | 236 | Base tier, capacity, item type, upgrade chain |
| `CrossMod/Storage/StorageUnitTierLoader.cs` | 111 | Load/register tier, lookup by tile frame |
| `CrossMod/Default/MagicStorageTier.cs` | 45 | Base tier bawaan Magic Storage |
| `CrossMod/Default/TierEmpty.cs` | 27 | Tier kosong (capacity 0) |
| `CrossMod/Default/TierTiny.cs` | 21 | Tier Tiny |
| `CrossMod/Default/TierBasic.cs` | 21 | Tier Basic |
| `CrossMod/Default/TierDemonite.cs` | 21 | Tier Demonite |
| `CrossMod/Default/TierCrimtane.cs` | 21 | Tier Crimtane |
| `CrossMod/Default/TierHellstone.cs` | 34 | Tier Hellstone |
| `CrossMod/Default/TierHallowed.cs` | 21 | Tier Hallowed |
| `CrossMod/Default/TierBlueChlorophyte.cs` | 21 | Tier BlueChlorophyte |
| `CrossMod/Default/TierLuminite.cs` | 21 | Tier Luminite |
| `CrossMod/Default/TierTerra.cs` | 21 | Tier Terra |

Catatan:

- Tier `Empty` dan `Tiny` tidak punya resep di source. `Empty` hanya muncul dari mekanik core removal; `Tiny` adalah tier bawaan tanpa resep.
- `StorageUnitTier.CoreItemType` adalah abstract. Built-in tier bypass validasi (`if (!(this is MagicStorageTier))`), jadi nilai `-1` tidak langsung melempar exception. Tapi kalau mekanik core insertion dipertahankan, `CoreItemType` harus menunjuk item core yang valid.
- Kalau Storage Core ditunda, semua tier non-Empty harus diubah agar `CoreItemType` mengembalikan `-1` (source change), atau item `StorageCore*` dipertahankan sebagai stub. Jangan biarkan `ModContent.ItemType<StorageCore>()` menunjuk tipe yang dihapus.
- `StorageUnitTierLoader.FindFromTileFrame` dipakai `StorageUnit.ItemType`, sedangkan `FindFromTile` dipakai `StorageUnit.KillTile`; keduanya harus dipertahankan.

### 1.4 Storage Core (optional, tetapi entangled dengan tier)

| File | Baris | Peran |
|---|---:|---|
| `Items/BaseStorageCore.cs` | 173 | Data unit terkompresi, hash, tooltip, save/load item |
| `Items/StorageCore.cs` + `StorageCoreDemonite.cs` + `StorageCoreCrimtane.cs` + `StorageCoreHellstone.cs` + `StorageCoreHallowed.cs` + `StorageCoreBlueChlorophyte.cs` + `StorageCoreLuminite.cs` + `StorageCoreTerra.cs` | 8 x 8 = 64 | Item core per tier |

Keputusan yang disarankan:

- Untuk port core pertama: **tunda Storage Core**. Tier tetap bisa dipakai dan di-upgrade tanpa core. `StorageUnitEmpty` menjadi konten mati, dan mekanik `InsertCore`/`RemoveItemsAndSpawnCore` di `TEStorageUnit` harus di-guard/dibuang.
- Kalau core insertion/removal ikut diport: `BaseStorageCore` wajib, dan compression `Ionic.Zlib` harus diganti `System.IO.Compression` atau disimpan uncompressed lewat `ItemIO`.
- Jangan biarkan `CoreItemType` menunjuk item yang tidak ada; `ModContent.GetModItem(-1)` akan null dan logika core bisa NRE.

### 1.5 Sistem, player, dan root (subset wajib)

| File | Baris | Peran | Aksi |
|---|---:|---|---|
| `Common/Systems/MagicUI.cs` | 713 | Buka/tutup UI storage, input global | Replace/adapt |
| `Common/Systems/MagicCache.cs` | 297 | Cache resep + cek ingredient | Trim/adapt |
| `Common/Systems/MagicRecipes.cs` | 233 | Recipe group core | Trim ke 3 group |
| `Players/StoragePlayer.cs` | 701 | Akses storage player, shift-click, deposit/withdraw | Adapt |
| `ItemData.cs` | 60 | Key item untuk index storage | Port |
| `Utility.cs` | 1.457 | Helper save/load, Point16 IO, tile resolve, item compare | Port subset (~450 baris) |
| `MagicStorageMod.cs` | ~102 | Load/register tier dan sistem | Trim |
| `NetHelper.cs` | 2.292 | Networking/security/audit | Stub no-op (~100 baris) |
| `InterfaceHelper.cs` | 74 | Load tekstur UI/tile | Adapt/replace |
| `StorageGUI.cs` | 925 | Logika UI storage | Replace (referensi) |
| `CraftingGUI.cs` | 2.791 | Logika UI crafting + recipe availability | Replace (referensi) |
| `Common/Systems/IValidateAtPostSetupContent.cs` + `LateTypeValidator.cs` | ~32 | Validasi tipe setelah setup | Optional |

`Utility.cs` subset yang wajib:

- `SafelyLoadItem`, `SafelyReadItem`, `SafelyWriteItem`, `AreStrictlyEqual`
- `CallOnStackHooks` (`ItemLoader.OnStack`)
- `ComputeDataHash`
- `ToWorldCoordinates`
- `ReadPoint16`, `Write(Point16)`
- `TakeLastIfLimitExists`
- `ResolveToTileEntity<T>`, `ResolveTileEntities`
- `SetVanillaAdjTiles` (adaptasi set water/lava/honey)

Jangan port seluruh `Utility.cs`: bagian networking custom item (`ItemLoader.HookNetReceive`, `EntityGlobalsEnumerator`) dan kompresi tidak dibutuhkan single-player.

### 1.6 UI: referensi, bukan port langsung

File UI asli yang perlu dibaca untuk perilaku:

- `UI/States/StorageUIState.cs` (1.633 baris)
- `UI/States/CraftingUIState.cs` (2.184 baris)
- `UI/States/BaseStorageUI.cs` (829 baris)
- `UI/States/BaseStorageUIAccessPage.cs` (657 baris)
- `UI/States/BaseStorageUIPage.cs` (46 baris)
- `UI/UISearchBar.cs` (410 baris), `UI/NewUISlotZone.cs` (221), `UI/MagicStorageItemSlot.cs` (121), `UI/NewUIButtonChoice.cs` (336), `UI/UIToggleButton.cs` (102), `UI/UIDropdownMenu.cs` (267), `UI/UIResizeButton.cs` (130), `UI/UISlotZone.cs` (145), `UI/UIButtonChoice.cs` (126)

Total state UI 6.860 baris + elemen UI 3.646 baris. Semua bergantung pada `SerousCommonLib.UI` dan helper yang tidak ada di BunnyLoader.

Rekomendasi:

- Ganti dengan UI minimal sendiri memakai `Terraria.UI` + `Terraria.GameContent.UI.Elements` (lihat bagian 3).
- Cukup 5 komponen: panel storage, grid item + scroll, search bar, panel crafting + daftar resep, tombol deposit/withdraw.
- Perilaku yang harus dipertahankan: klik item untuk withdraw, shift-klik untuk deposit/withdraw cepat, scroll, search, sort basic, dan update saat isi storage berubah.

### 1.7 Aset dan lokalisasi minimal

Aset yang perlu ikut:

- Tekstur tile: `Components/StorageHeart.png`, `StorageUnit.png`, `StorageComponent.png`, `StorageConnector.png`, `StorageAccess.png`, `CraftingAccess.png`, plus `*_Highlight.png` untuk komponen yang punya highlight.
- Tekstur item: semua `Items/*.png` untuk 24 item core + `RadiantJewel`/`ShadowDiamond` bila resep 1:1.
- Lokalisasi: key tooltip dan pesan UI yang benar-benar dipakai (`Mods.MagicStorage.Items.*`, `Mods.MagicStorage.UI.*`). Key yang tidak dipakai UI custom tidak perlu diport.

### 1.8 Dependency item yang tidak boleh terlupa

- `Items/RadiantJewel.cs` - bahan resep `UpgradeTerra`.
- `Items/RadiantJewelDrop.cs` - sumber drop RadiantJewel (bisa disederhanakan; drop rule asli memakai `Common.DropRules` + pity).
- `Items/ShadowDiamond.cs` - anggota grup `AnyDiamond` (alternatif Diamond).
- `Items/ShadowDiamondDrop.cs` / `ShadowDiamondCondition.cs` - sumber drop ShadowDiamond; bergantung `StorageWorld`.
- `Items/BiomeGlobe.cs` tidak wajib untuk storage; jangan ikutkan hanya karena ada di folder `Items`.
- `Stations/*` (combined stations/altar) tidak wajib; `CraftingAccess` menerima station vanilla dari inventory player, bukan item station Magic Storage.

Kalau drop ShadowDiamond/RadiantJewel dinggap di luar scope, resep tidak lagi 1:1. Minimal: pertahankan item dan sederhanakan drop rule, atau ganti group/recipe dengan item vanilla dan tandai sebagai perubahan sadar.

## 2. Dependency tree

```
MagicStorageMod
├─ CrossMod/Storage/StorageUnitTierLoader
│  └─ StorageUnitTier (base)
│     ├─ CrossMod/Default/MagicStorageTier
│     │  ├─ TierEmpty, TierTiny, TierBasic
│     │  ├─ TierDemonite, TierCrimtane, TierHellstone
│     │  ├─ TierHallowed, TierBlueChlorophyte
│     │  └─ TierLuminite, TierTerra
│     ├─ Items/BaseStorageUnitItem  -> StorageUnit* item
│     ├─ Items/BaseStorageUpgradeItem -> Upgrade* item
│     └─ Items/BaseStorageCore (optional) -> StorageCore* item
│
├─ Common/Systems/MagicRecipes
│  ├─ RecipeGroup.Register("MagicStorage:AnyChest", ...)
│  ├─ RecipeGroup.Register("MagicStorage:AnySilverBar", ...)
│  └─ RecipeGroup.Register("MagicStorage:AnyDiamond", ...)
│
├─ Players/StoragePlayer
│  ├─ Components/TEStorageHeart
│  │  ├─ Components/TEStorageCenter
│  │  │  ├─ Components/TEStorageComponent
│  │  │  │  ├─ Components/StorageComponent (ModTile)
│  │  │  │  └─ Components/TEAbstractStorageUnit
│  │  │  │     └─ Components/TEStorageUnit
│  │  │  │        ├─ ItemData
│  │  │  │        ├─ StorageAggregator (replace lokal)
│  │  │  │        └─ NetCompression (drop/no-op di SP)
│  │  │  ├─ Components/TEStorageAccess
│  │  │  │  └─ Components/StorageAccess (ModTile)
│  │  │  └─ Components/TECraftingAccess
│  │  │     └─ Components/CraftingAccess (ModTile)
│  │  ├─ Utility (subset save/load, Point16, tile resolve)
│  │  └─ NetHelper (stub SP)
│  ├─ Common/Systems/MagicUI
│  │  └─ UI custom (menggantikan UI/States/*)
│  └─ StorageGUI/CraftingGUI (referensi logika)
│
├─ ItemData -> ItemDefinition (TagSerializable)
├─ Utility -> ItemIO, TagCompound, ItemLoader.OnStack
└─ Terraria.UI subset -> panel/grid/scroll/search
```

Rantai save/load core:

```
World save
└─ TEStorageHeart.SaveData
   ├─ TEStorageComponent.SaveData (center Point16 -> ADAPT)
   └─ TEStorageCenter.SaveData
      └─ ComponentManager.Save
         └─ List<Point16> -> ADAPT

TEStorageUnit.SaveData
├─ TEAbstractStorageUnit.SaveData (center X/Y, aman)
└─ List<Item> -> ItemIO.Save -> TagCompound "Items" (aman)
```

Rantai deposit single-player:

```
StorageAccess tile right-click
└─ StoragePlayer.OpenStorage / TEStorageHeart
   └─ Main.netMode == 0 -> DepositItem/TryWithdraw langsung
      └─ TEStorageUnit.DepositItem/TryWithdraw
         └─ ItemData index + Stack
```

## 3. API BunnyLoader yang kompatibel

Tabel ini yang bisa dipakai langsung tanpa adapter besar.

| Kebutuhan | API BunnyLoader | Bukti |
|---|---|---|
| Mod type/item/tile/tile entity | `ModType`, `ModItem`, `ModTile`, `ModTileEntity`, `ModSystem`, `ModPlayer` | API dump, source mirror |
| Tier registry | `Mod.AddContent(ILoadable)`, `ModTypeLookup<T>.Register` | API `Mod.AddContent`; `ModTypeLookup.cs:6` |
| Cari tile entity | `TileEntity.TryGet<T>(Point16, out T)`, `TileEntity.TryGet<T>(int,int,out T)` | API `TileEntity.TryGet` |
| Place/kill tile entity | `ModTileEntity.Place`, `ModTileEntity.Kill`, `TileEntity.Place` | API |
| Posisi/ID tile entity | `TileEntity.ID` (`ref int`), `TileEntity.Position` (`ref Point16`) | API |
| Save/load item | `ItemIO.Save(Item)`, `ItemIO.Load(TagCompound)`, `ItemIO.Load(Item,TagCompound)` | `ItemIO.cs:7,38,46` |
| Save data mod item | `ModItem.SaveData/LoadData` dipanggil lewat `ItemLoader.SavedText/LoadText` | `ItemIO.cs:16,55`; `ItemLoader.cs:611,630` |
| Tag primitive/list | `TagCompound.Set`, `GetList<T>`, `TryGet<T>`, `GetShort`, `GetInt`, `GetByteArray` | API/source |
| ItemDefinition | `ItemDefinition` TagSerializable, `EntityDefinition` | API |
| Recipe | `Recipe.Create`, `Register`, `AddIngredient(ModItem,int)`, `AddIngredient(int,int)`, `AddRecipeGroup(string,int)`, `AddTile(int)`, `AddCondition`, `AddDecraftCondition` | API `Recipe` |
| Recipe group | `RecipeGroup.Register(string,string,params int[])`, `Register(string,Func<string>,params int[])`, `RecipeGroup.Contains(int)`, `RecipeGroup.RegisteredId`, `RecipeGroup.GetGroupFakeItemId` | API `RecipeGroup` |
| Vanilla recipe group | `Terraria.ID.RecipeGroups.Wood`, `.IronBar`, dll. | API interop `RecipeGroups` |
| Cek resep tersedia | `RecipeLoader.RecipeAvailable(Recipe)` | API `RecipeLoader` |
| Recipe list | `Main.recipe` (`GameArray<Recipe>`), `Recipe.numRecipes` (`ref int`), `Recipe.FindRecipes(bool)` | API `Main`, `Recipe` |
| Item slot | `ItemSlot.Handle(ref Item,int context)`, `ItemSlot.Draw(...)`, `ItemSlot.MouseHover(...)` | API `ItemSlot` |
| Item stack | `Item.CanStack(Item,Item)`, `ItemLoader.OnStack`, `Item.Clone` | API `Item`; source |
| Item default | `new Item(int type,int stack=1,int prefix=0)`, `Item.New()`, `Item.TurnToAir()` | API `Item` |
| Player item | `Player.GetItem(Item,GetItemSettings,bool)`, `Player.QuickSpawnItem(IEntitySource,Item)`, `GetItemSettings.InventoryEntityToPlayerInventorySettings` | API `Player`, `GetItemSettings` |
| Player anchor | `Player.tileEntityAnchor` fields `interactEntityID`, `X`, `Y` | API `PlayerInteractionAnchor` |
| Sound | `SoundEngine.PlaySound(int type, Vector2 position)`, `SoundEngine.PlaySound(in SoundStyle, Vector2?)` | API `SoundEngine` |
| Tile data | `Tile.TileFrameX`, `Tile.TileFrameY`, `Tile.TileType`, `Tile.HasTile` (short/ushort/bool) | API `Tile` |
| Tile entity data | `TileObjectData`, `AnchorData`, `PlacementHook` | API |
| Smart interact | `SmartInteractScanSettings`, `TileDrawing.IsVisible` | API |
| Highlight tile | `ModTile.HighlightTexture` | API `ModTile` |
| Drop tile | `ModTile.GetItemDrops(int,int)`, `ModTile.RegisterItemDrop(int,params int[])`, `ModTile.KillTile(...)` | API `ModTile` |
| Netcode tile | `ModTileEntity.NetSend/NetReceive`, `NetMessage.SendTileSquare`, `TileChangeType` | API |
| UI dasar | `UIElement`, `UIState`, `UserInterface`, `UIText`, `UIPanel`, `UIImageButton`, `UIImage`, `UIScrollbar`, `UIList`, `GameInterfaceLayer`, `UIInput`, `UIMouseEvent` | API/source |
| Config | `ModConfig`, `ConfigScope`, `ItemDefinition` | API |
| Lokalisasi | `Language.GetText`, `Language.GetTextValue`, `Language.GetOrRegister`, `LocalizedText.Format` | API `Language` |
| Tooltip | `ModItem.Tooltip`, `ModifyTooltips(List<TooltipLine>)`, `TooltipLine.Text` | API `ModItem` |
| Autoload | `AutoloadAttribute`, `Mod.AddContent` | `AutoloadAttribute.cs:7`; API |
| Hook sistem | `ModSystem.PostSetupContent`, `AddRecipeGroups`, `PostAddRecipes`, `ModifyInterfaceLayers`, `UpdateUI`, `PostDrawInterface` | `ModSystem.cs:99,119,121` |
| Hook player | `ModPlayer.SaveData/LoadData`, `ModPlayer.GetItem`? (cek signature saat implementasi) | API `ModPlayer` |
| Entity source | `EntitySource_TileUpdate`, `EntitySource_TileBreak`, `EntitySource_Parent`, `EntitySource_Misc` | API |

## 4. API tidak kompatibel dan adapter yang diperlukan

### 4.1 Compile-time mismatch

| # | Source Magic Storage | Kondisi BunnyLoader | Bukti source | Pengganti |
|---:|---|---|---|---|
| 1 | `TileEntity.ByPosition.TryGetValue(Point16, out TileEntity)` | `TileEntity.ByPosition` bertipe `ref GameObject`; `GameObject` hanya punya `Pointer`, `IsNull`, `ClassName` | `Components/StorageAccess.cs:40,77,164`; `Components/StorageUnit.cs:66,111`; `Interop/GameTypes.cs:13` | `TileEntity.TryGet<T>(pos, out te)` atau `TryGet<T>(i,j,out te)` |
| 2 | `TileEntity.ByID[...]` | `ByID` juga `GameObject` | source core beberapa tempat | `TileEntity.TryGet` / resolve manual |
| 3 | `ModTile.ItemType(int frameX,int frameY)` | `ModTile` tidak punya override `ItemType` | `Components/StorageUnit.cs:40` | override `GetItemDrops(int,int)` dan hitung tier dari frame; atau drop manual di `KillTile` |
| 4 | `PlayerInteractionAnchor.Set(id,x,y)` / `.Clear()` | hanya field `interactEntityID`, `X`, `Y` | `Components/StorageAccess.cs:166`; `Players/StoragePlayer.cs:418` | assign field langsung |
| 5 | `Player.SetTalkNPC(-1,false)` | hanya `SetTalkNPC(int npcIndex)` | `Components/StorageAccess.cs:129`; `Players/StoragePlayer.cs:318` | `SetTalkNPC(-1)` |
| 6 | `Player.GetItem(int player,Item,GetItemSettings)` | `GetItem(Item,GetItemSettings,bool disableMerge=false)` | `Players/StoragePlayer.cs:475` | buang index player |
| 7 | `Player.QuickSpawnItem(IEntitySource,Item,int stack)` | overload `(source,item)`, `(source,int,int)`, `(source,item,settings)` | `Players/StoragePlayer.cs:490` | `QuickSpawnItem(source,item)`; stack sudah ada di item |
| 8 | `SoundEngine.PlaySound(ref SoundID.X, null, callback)` | `SoundID` adalah `int`; overload `PlaySound(int,Vector2)` dan `PlaySound(in SoundStyle,Vector2?)`; tidak ada callback | `Components/StorageAccess.cs:111,118,145,169` | `SoundEngine.PlaySound(SoundID.MenuClose, null)` (int overload), buang `ref` dan callback |
| 9 | `Item.NewItem(IEntitySource,Vector2,Item,bool,bool,bool)` | overload yang ada berbasis tipe/rect/`Vector2 center`; tidak menerima `Item` utuh | `Components/TEStorageUnit.cs:401` | `Item.NewItem(source, center, type, stack, prefix)` lalu salin `ModItem` data ke `Main.item` hasil spawn; atau helper lokal |
| 10 | `new EntitySource_TileEntity(tileEntity, null)` | tipe ini tidak ada | `Components/TEStorageUnit.cs:401` | `EntitySource_TileUpdate(x,y)` / `EntitySource_Parent(tileEntity)` / `EntitySource_Misc("MagicStorage")` |
| 11 | `Item.SetDefaults(0, true, (ItemVariant)null)` | `SetDefaults(int, ItemVariant)` tanpa default parameter | `Components/TEStorageUnit.cs:176` | `new Item()` atau `item.SetDefaults(0, default)` |
| 12 | `Item.TurnToAir(false)` | hanya `TurnToAir()` | `Components/TEStorageUnit.cs:245` | `TurnToAir()` |
| 13 | `TileEntity.ByPosition.ContainsKey` | sama seperti #1 | `Components/StorageUnit.cs:66` | `TileEntity.TryGet<T>` |
| 14 | `RecipeGroup.recipeGroups[id]` | `recipeGroups` bertipe `ref GameObject` | `CraftingGUI.cs:513,1719,1760`; `MagicCache.cs:45,217` | registry lokal `Dictionary<int,RecipeGroup>` saat register; untuk vanilla pakai `Terraria.ID.RecipeGroups` |
| 15 | `RecipeGroup.ValidItems` / `.ContainsItem` | `ValidItems` GameObject; method yang ada `Contains(int)` | `CraftingGUI.cs:1721,1725`; `MagicCache.cs:217` | `group.Contains(type)` untuk pengecekan; untuk enumerasi simpan `int[]` sendiri |
| 16 | `RecipeGroup.recipeGroupIDs` / `RegisterGroup` / `RegisterGroupClone` | tidak ada; yang ada `RecipeGroup.Register(...)` | `MagicRecipes.cs:219-228` | register group sendiri, simpan `RegisteredId`; jangan clone group vanilla |
| 17 | `RecipeGroupID.Wood/Sand/IronBar/...` | tipe `RecipeGroupID` tidak ada | `CraftingGUI.cs:1693-1709`; item core resep | `Terraria.ID.RecipeGroups.Wood` dll. |
| 18 | `Recipe.Available` | tidak ada | `CraftingGUI` | `RecipeLoader.RecipeAvailable(recipe)` |
| 19 | `ContentSamples.ItemsByType.Keys` | `ItemSamples` tidak punya `Keys` | `MagicRecipes.cs:37`; `MagicCache.cs:243` | loop `Enumerable.Range(1, ItemLoader.ItemCount - 1)` + indexer/TryGetValue |
| 20 | `ModifyResearchSorting(ref ItemGroup)` | BL memakai `ref Terraria.ID.ContentSamples.CreativeHelper.ItemGroup` | `BaseStorageCore.cs:38`; `RadiantJewel.cs` | ganti tipe enum atau hapus override |
| 21 | `Sets.BasicChest`, `Sets.ShimmerTransformToItem`, `Sets.RoomNeeds` | top-level `Sets` tidak ada; native ada di `TileID.Sets` | `StorageComponent`; `CraftingAccess`; `StorageUnit` | `TileID.Sets.BasicChest`, `TileID.Sets.ShimmerTransformToItem`, `TileID.Sets.RoomNeeds` |
| 22 | `Sets.CountsAsWaterSource/LavaSource/HoneySource/ShimmerSource` | tidak ada; yang ada `CountsAsWaterForCrafting`, `CountsAsLavaForCrafting`, `CountsAsHoneyForCrafting`; tidak ada shimmer crafting | `Utility.SetVanillaAdjTiles`; `CraftingGUI` | pakai set `*ForCrafting`; untuk source liquid cek `Main.tile`; shimmer tidak didukung |
| 23 | `PlayerInput` / `PlayerInput.Triggers` | tipe `Terraria.GameInput.PlayerInput` tidak ada di dump | `Components/StorageAccess.cs:157-159` | `Main.mouseLeft/Right`, `Main.keyState`, `Main.oldKeyState`, atau helper input lokal |
| 24 | `Main.CreativeMenu.CloseMenu()` | `CreativeUI` hanya punya `IsNull` | `Components/StorageAccess.cs:163` | drop; atau tutup inventory manual (`Main.playerInventory = false`) |
| 25 | `Main.hidePlayerCraftingMenu` | BL memakai `Main.craftingHide` | `Common/Systems/MagicUI.cs:158` | `Main.craftingHide = true/false` |
| 26 | `Language.GetText` | **Ada** di BL (`Language.GetText(string)`) | `BaseStorageCore.cs:31` | tidak perlu diubah |
| 27 | `TooltipHelper.FindAndRemoveLine/FindAndModify` | `SerousCommonLib` tidak ada | `BaseStorageCore.cs:71-97` | helper lokal di atas `List<TooltipLine>`; cari `line.Text`/`line.Name` |
| 28 | `Ionic.Zlib` + `NetCompression` | `Ionic.Zlib` tidak ada | `BaseStorageCore.cs:4,149-171`; `TEStorageUnit.cs:630-731` | `System.IO.Compression.DeflateStream`/`GZipStream`, atau buang kompresi dan pakai `ItemIO.Save` |
| 29 | `SerousCommonLib.UI` (`EnhancedItemSlotV2`, `UISearchBar`, dll.) | tidak ada; hanya subset `Terraria.UI` | UI/States/*; UI/* | UI custom |
| 30 | `EntityGlobalsEnumerator<GlobalItem>` / `ItemLoader.HookNetReceive` | tidak ada di API publik | `Utility.cs:645` | buang fungsi net-data custom untuk SP |
| 31 | `ModItem.ModifyResearchSorting` enum | beda tipe | `BaseStorageCore.cs:38` | lihat #20 |
| 32 | `Condition.DownedMechBossAll` | BL punya `Condition.DownedAllMechBosses` | `CraftingAccess` (recipe condition) | ganti nama, atau buang karena decrafting di luar scope |
| 33 | `ItemSlot.Context.*` vanilla | `ItemSlot` hanya menerima `int context`; tidak ada konstanta Context | UI asli memakai `MagicSlotContext` sendiri | pakai konstanta int sendiri; jangan andalkan `ItemSlot.Context` |

### 4.2 Runtime mismatch (tidak selalu compile error, tapi rusak saat jalan)

| # | Lokasi | Masalah | Bukti | Perbaikan |
|---:|---|---|---|---|
| R1 | `TEStorageComponent.SaveData/LoadData` | `Point16` ditulis ke `TagCompound` dan dibaca `TryGet<Point16>`; `Point16` bukan `TagSerializable` | `Components/TEStorageComponent.cs:388,398` | simpan `short X`, `short Y` (atau satu `int`), load balik ke `Point16` |
| R2 | `TEStorageCenter.ComponentManager.Save/Load` | `List<Point16>` disimpan ke TagCompound dan dibaca `GetList<Point16>`; `TagConvert` tidak mendukung `Point16` | `Components/TEStorageCenter.cs:567,597` | simpan list `TagCompound` berisi X/Y, atau `int[]` encoded; perbaiki juga key `"locations"` vs `"components"` |
| R3 | `TEStorageCenter.ComponentManager.Save` vs `Load` | Save menulis `"locations"`, Load membaca `"components"` | `Components/TEStorageCenter.cs:567,593,597` | samakan key; ini bug source yang harus diperbaiki saat port |
| R4 | `Utility.AreStrictlyEqual` | memakai `ItemIO.Send` yang tidak menulis data mod; dua item beda data bisa dianggap sama | `Utility.cs:724-788`; `ItemIO.cs:62` | bandingkan `ItemIO.Save` per item (TagCompound) atau `ModItem.SaveData` |
| R5 | `StorageAggregator.CanCombineItems` | bergantung `LoaderUtils.HasOverride` dan Default/unloaded item | `CrossMod/Storage/StorageAggregator.cs` | helper lokal: `Item.CanStack` + perbandingan data |
| R6 | `TEStorageUnit.NetSend/NetReceive` | memakai `NetCompression` + `Ionic.Zlib` + `Point16` binary | `Components/TEStorageUnit.cs:604-735` | no-op untuk SP; atau port `Utility.Write(Point16)`/`ReadPoint16` + Deflate |
| R7 | `TEStorageComponent.NetSend/NetReceive` | `writer.Write(Point16)` / `reader.ReadPoint16()`; BL tidak punya | `Components/TEStorageComponent.cs:373,381` | port extension `Write(this BinaryWriter, Point16)` / `ReadPoint16` dari `Utility.cs`, atau no-op SP |
| R8 | `TEStorageHeart.SaveData` | menyimpan `RemoteAccesses`/`EnvironmentAccesses` dan `_uniqueItemsPutHistory` | `Components/TEStorageHeart.cs:1084-1124` | buang dua list remote/environment; history opsional |
| R9 | `StorageWorld` | dipakai drop rule ShadowDiamond / help tips / migration | `Items/ShadowDiamondDrop.cs` | drop `StorageWorld`; sederhanakan drop rule atau buang item dari group |
| R10 | `NetHelper` | 55 call site unconditional di komponen core, berisi security/audit/multiplayer | `Components/*.cs` | stub semua method yang dipanggil dengan signature sama, body no-op |
| R11 | `BaseStorageCore` data compression | `NetCompression` + `Ionic.Zlib`; kalau diport tanpa adaptasi, item core tidak bisa retrieve data | `BaseStorageCore.cs:139-171` | Deflate/GZip atau simpan list item via `ItemIO.Save` |
| R12 | `Item.NewItem` untuk core | source spawn item utuh; BL overload tidak menerima item utuh | `TEStorageUnit.cs:401` | helper: spawn tipe, lalu salin `stack`, `prefix`, dan `ModItem` data ke item hasil spawn |
| R13 | `MagicCache` recipe availability | cache asli memakai `ValidItems`, `RecipeGroup.recipeGroups`, sorting/filtering | `MagicCache.cs:45,217,243` | cache minimal: map item -> resep, cek `recipe.HasIngredient`/`AcceptedByGroup` |
| R14 | `CraftingGUI.IsAvailable` recursive | recursion + Shimmer + `ItemData(ItemInfo)` | `CraftingGUI.cs:502` | jalur normal saja (`IsAvailable_CheckNormalRecipe`) untuk core |
| R15 | `Main.recipe.Take(...)` | `GameArray<Recipe>` implements IEnumerable, jadi aman kalau `Recipe` unmanaged; kalau tidak, loop index | API `GameArray<T>` | pakai `for (int i = 0; i < Recipe.numRecipes; i++)` untuk aman |
| R16 | `ItemIO.Save` item type | menyimpan mod item lewat nama mod + nama item; kalau mod rename, data lama hilang | `ItemIO.cs:11-25` | tidak ada fix di core; catat sebagai batasan |
| R17 | `ItemIO.Send` | tidak menulis data mod | `ItemIO.cs:62-70` | single-player aman; jangan pakai untuk sinkronisasi item core |
| R18 | `ModTile.GetItemDrops` | drop default tidak tahu tier dari frame | `StorageUnit.cs` | override `GetItemDrops` atau drop manual di `KillTile` |

## 5. Dependency yang bisa dibuang

Semua di bawah ini di luar scope core dan boleh tidak diport.

### 5.1 Security, network, audit

- `Common/Systems/SecuritySystem.cs`
- `Common/Systems/Auditing/*` (44 file)
- `Common/Players/SecurityPlayer.cs`, `OperatorPlayer.cs`, `DuplicationItemsIntegration.cs`
- `Common/Systems/Netcode.cs`, `ServerActionsQueue.cs`, `NetworkActionResult.cs`, `NetworkReportCategory.cs`, `StringScrambling.cs`
- `NetHelper.cs` bagian security/audit (sisakan stub)
- `UI/Security/*`, `UI/Input/Security*`
- `MessageType.cs` (mayoritas)
- `Configs/MagicStorageServerConfig.cs`

### 5.2 Remote, environment, portable, locator

- `Components/RemoteAccess.cs`, `TERemoteAccess.cs`, `EnvironmentAccess.cs`, `TEEnvironmentAccess.cs`
- `Items/RemoteAccess.cs`, `EnvironmentAccess.cs`, `StorageSecurity.cs`
- `Items/PortableAccess*.cs`, `PortableCraftingAccess*.cs`
- `Items/Locator.cs`, `LocatorDisk.cs`
- `Common/Systems/PortableAccessAreas.cs`, `RemoteAccess` UI
- `Components/TEStorageCenter` branch `LinkRemoteAccess`/`LinkEnvironmentAccess`

### 5.3 Shimmer, decrafting, recurrent recipes

- `Components/DecraftingAccess.cs`, `TEDecraftingAccess.cs`
- `Items/DecraftingAccess.cs`
- `Common/Systems/Shimmering/*` (13 file)
- `Common/Systems/RecurrentRecipes/*` (16 file)
- `UI/States/DecraftingUIState.cs`, `UI/History/Shimmer*`
- `CraftingGUI` recursive path, `MagicCache` `LazyRecipe` recursion
- `Items/ShimmerDisplay/*`

### 5.4 NPC, automaton, world extras

- `NPCs/*`
- `Common/Systems/AutomatonGenPass.cs`
- `Common/Systems/StorageWorld.cs` (help tips, ShadowDiamond flag, migration)
- `Common/Systems/MagicStorageExtraMigration.cs`
- `Common/DropRules/*` (kecuali drop rule sederhana yang mau dipertahankan)
- `Common/Global/*`, `Common/MapObjects/*`, `Common/Commands/*`
- `Common/Players/DuplicationItemsIntegration.cs`
- `Common/Systems/InfiniteItemsForCrafting.cs`
- `Common/Systems/HiddenRecipes.cs` (kecuali fitur favorite/hide resep mau diport)
- `Common/Systems/LateTypeValidator.cs` (opsional)

### 5.5 CrossMod dan sorting/filtering

- `CrossMod/Calls/*`, `CrossMod/Control/*`, `CrossMod/Modifiers/*`
- `CrossMod/Sorting/*`, `CrossMod/Filtering/*`
- `CrossMod/Storage/StorageAggregator.cs` + `StorageAggregatorLoader.cs` (ganti helper lokal)
- `CrossMod/Default` selain `Tier*.cs` dan `MagicStorageTier.cs`
- `Sorting/*` (22 file)
- `StorageTierModifier` (validasi tier pihak ketiga)

### 5.6 UI, IL, mod build

- `UI/States/*` (kecuali dibaca sebagai referensi)
- `UI/*` elemen Serous
- `Edits/*` (15 file)
- `CheckModBuildVersionBeforeJIT.cs`, `OutdatedModBuildException.cs`, `IndatedModBuildException.cs`, `PreJITFilter.cs`
- `_External/*` (shim compiler, tidak perlu)
- `Stations/*`
- `Modules/*`
- `Examples/*`
- `TagHandlers/*`
- `Common/Threading/*` (kecuali helper yang terbukti dipakai)
- `Common/IO/*` kecuali `ReadWriteExtensions`/`BitBuffer` yang dipakai ulang
- `Ionic.Zlib`, `SerousCommonLib`, `Terraria.ModLoader.Default.Unloaded*`

## 6. Urutan implementasi paling aman

Prinsip: jangan port UI dulu; selesaikan data + save/load + operasi storage, baru UI. Setiap fase harus lulus gate sebelum lanjut.

### Fase 0 - Fondasi adapter

- Buat helper `Point16` Tag IO (`SavePoint16`, `LoadPoint16`).
- Buat helper spawn item utuh.
- Buat helper input (`MouseLeft`, `MouseRight`, `Shift`).
- Buat stub `NetHelper` dengan semua signature yang dipanggil core.
- Buat helper compare item (`ItemIO.Save` TagCompound).
- Gate: project compile dengan stub, tanpa komponen storage.

### Fase 1 - Tier + item + resep

- Port `StorageUnitTier`, loader, dan 10 tier bawaan.
- Port 24 item core + `RadiantJewel`/`ShadowDiamond` bila resep 1:1.
- Port 3 recipe group: `AnyChest`, `AnySilverBar`, `AnyDiamond`.
- Gate: semua item muncul, resep terdaftar, tidak ada `RecipeGroup` null/ID mismatch.

### Fase 2 - Tile + tile entity skeleton

- Port `StorageComponent`, 5 tile core.
- Port `TEStorageComponent`, `TEStorageCenter`, `TEAbstractStorageUnit`, `TEStorageUnit`, `TEStorageHeart`, `TEStorageAccess`, `TECraftingAccess`.
- Ganti semua `TileEntity.ByPosition/ByID` ke `TileEntity.TryGet`.
- Gate: place/kill tile, tile entity muncul, network komponen ter-link, save/load world tidak crash.

### Fase 3 - Storage core operations

- Port `TEStorageUnit.DepositItem/TryWithdraw/WithdrawStack`, capacity, `ItemData` index.
- Port `TEStorageHeart.DepositItem/TryDeposit/Withdraw/TryWithdraw/HasItem/GetStoredItems`.
- Gate: deposit/withdraw via debug command atau UI sementara, item dan stack tetap benar setelah reload world.

### Fase 4 - Player interaction

- Port `StoragePlayer` (akses, shift-click, quick stack, open/close).
- Port `StorageAccess`/`CraftingAccess` tile interaction, smart interact, anchor.
- Gate: klik kanan membuka akses, shift-click deposit/withdraw, tidak ada crash input.

### Fase 5 - UI storage custom

- Tulis UI minimal: panel, grid, scroll, search, tombol withdraw/deposit.
- Hubungkan ke `TEStorageHeart` via `StoragePlayer`/`MagicUI`.
- Gate: buka/tutup, scroll, search, withdraw, deposit, refresh saat isi berubah.

### Fase 6 - Crafting interface

- Port `TECraftingAccess` 45 slot, station adjacency.
- Port `CraftingGUI` jalur normal (tanpa recursion/Shimmer).
- Gate: recipe muncul sesuai station + ingredient, craft memotong item storage dengan benar.

### Fase 7 - Upgrade + core (opsional)

- Port `BaseStorageUpgradeItem` + 7 upgrade item (sudah di Fase 1).
- Kalau core insertion diport: `BaseStorageCore` + `InsertCore`/`RemoveItemsAndSpawnCore` + compression adapter.
- Gate: upgrade menambah capacity, item tetap; core insert/remove mempertahankan item.

### Fase 8 - Polish

- Tooltip, drop rule sederhana, config minimal (`GlowNewItems`, `ClearSearchText`), lokalisasi.
- Gate: tidak ada regresi save/load, tidak ada `NullReferenceException` saat world load.

## 7. Compile blocker

Urutan berdasarkan dampak. Semua path relatif terhadap source Magic Storage 2025.7.

### P0 - Wajib dibereskan sebelum compile

1. `TileEntity.ByPosition` / `ByID` bertipe `GameObject`
   - Lokasi: `Components/StorageAccess.cs:40,77,164`; `Components/StorageUnit.cs:66,111`; `Utility.ResolveToTileEntity`.
   - Fix: `TileEntity.TryGet<T>(pos, out te)`.
2. `ModTile.ItemType` tidak ada
   - Lokasi: `Components/StorageUnit.cs:40`.
   - Fix: override `GetItemDrops(int,int)` atau drop manual di `KillTile`.
3. `PlayerInteractionAnchor.Set/Clear` tidak ada
   - Lokasi: `Components/StorageAccess.cs:166`; `Players/StoragePlayer.cs:418`.
   - Fix: assign `interactEntityID`, `X`, `Y` langsung.
4. `Player.SetTalkNPC(int,bool)` tidak ada
   - Lokasi: `Components/StorageAccess.cs:129`; `Players/StoragePlayer.cs:318`.
   - Fix: `SetTalkNPC(-1)`.
5. `Player.GetItem(int,Item,GetItemSettings)` tidak ada
   - Lokasi: `Players/StoragePlayer.cs:475`.
   - Fix: `player.GetItem(item, settings, false)`.
6. `Player.QuickSpawnItem(source,item,int)` tidak ada
   - Lokasi: `Players/StoragePlayer.cs:490`.
   - Fix: `QuickSpawnItem(source,item)`.
7. `SoundEngine.PlaySound(ref SoundID.X, null, callback)` tidak ada
   - Lokasi: `Components/StorageAccess.cs:111,118,145,169`.
   - Fix: `SoundEngine.PlaySound(SoundID.MenuClose, null)` (int overload).
8. `Item.NewItem(IEntitySource,Vector2,Item,bool,bool,bool)` tidak ada
   - Lokasi: `Components/TEStorageUnit.cs:401`.
   - Fix: helper spawn item utuh.
9. `EntitySource_TileEntity` tidak ada
   - Lokasi: `Components/TEStorageUnit.cs:401`.
   - Fix: `EntitySource_TileUpdate` / `EntitySource_Parent` / `EntitySource_Misc`.
10. `Item.SetDefaults(0, true, null)` / `TurnToAir(false)` tidak ada
    - Lokasi: `Components/TEStorageUnit.cs:176,245`.
    - Fix: `new Item()` / `TurnToAir()`.
11. `RecipeGroup.recipeGroups/recipeGroupIDs/ValidItems/RegisterGroup/RegisterGroupClone/RecipeGroupID`
    - Lokasi: `CraftingGUI.cs:513,1693-1762`; `MagicCache.cs:45,217`; `MagicRecipes.cs:219-228`.
    - Fix: registry lokal + `RecipeGroup.Register` + `Terraria.ID.RecipeGroups`.
12. `Sets.*` top-level dan `Sets.CountsAs*Source`
    - Lokasi: `StorageComponent`, `CraftingAccess`, `Utility.SetVanillaAdjTiles`.
    - Fix: `TileID.Sets.*`; `*ForCrafting` untuk station; cek `Main.tile` untuk liquid.
13. `PlayerInput` tidak ada
    - Lokasi: `Components/StorageAccess.cs:157-159`.
    - Fix: input helper lokal.
14. `Main.CreativeMenu.CloseMenu()` tidak ada
    - Lokasi: `Components/StorageAccess.cs:163`.
    - Fix: drop/manual close.
15. `Main.hidePlayerCraftingMenu` tidak ada
    - Lokasi: `Common/Systems/MagicUI.cs:158`.
    - Fix: `Main.craftingHide`.
16. `SerousCommonLib.UI` / `TooltipHelper` tidak ada
    - Lokasi: semua `UI/States/*`; `BaseStorageCore.cs:71-97`.
    - Fix: UI custom; helper tooltip lokal.
17. `Ionic.Zlib` / `NetCompression` tidak ada
    - Lokasi: `BaseStorageCore.cs:4,149-171`; `TEStorageUnit.cs:630-731`.
    - Fix: Deflate/GZip atau drop kompresi.
18. `ItemGroup` enum beda
    - Lokasi: `BaseStorageCore.cs:38`; item lain yang override `ModifyResearchSorting`.
    - Fix: ganti ke `Terraria.ID.ContentSamples.CreativeHelper.ItemGroup` atau hapus override.
19. `Condition.DownedMechBossAll` tidak ada
    - Lokasi: `CraftingAccess` recipe condition.
    - Fix: `Condition.DownedAllMechBosses` atau drop (decrafting di luar scope).

### P1 - Wajib dibereskan sebelum save/load dianggap aman

20. `Point16` di `TagCompound`
    - Lokasi: `Components/TEStorageComponent.cs:388,398`.
    - Fix: simpan X/Y short.
21. `List<Point16>` di `TagCompound`
    - Lokasi: `Components/TEStorageCenter.cs:567,597`.
    - Fix: list TagCompound/int encoded; samakan key `"locations"`/`"components"`.
22. `NetSend/NetReceive` `Point16` binary
    - Lokasi: `Components/TEStorageComponent.cs:373,381`.
    - Fix: port extension `Write(Point16)`/`ReadPoint16` dari `Utility.cs` atau no-op SP.
23. `AreStrictlyEqual` tidak membandingkan data mod
    - Lokasi: `Utility.cs:724-788`; `ItemIO.cs:62`.
    - Fix: bandingkan `ItemIO.Save` TagCompound.
24. `StorageAggregator` / `LoaderUtils` / unloaded item
    - Lokasi: `CrossMod/Storage/StorageAggregator.cs`, `StorageAggregatorLoader.cs`.
    - Fix: helper lokal; jangan port loader.

### P2 - Setelah core jalan

25. `ContentSamples.ItemsByType.Keys`
    - Lokasi: `MagicRecipes.cs:37`; `MagicCache.cs:243`.
    - Fix: iterasi range.
26. `Recipe.Available`
    - Lokasi: `CraftingGUI`.
    - Fix: `RecipeLoader.RecipeAvailable`.
27. `Recipe.numRecipes` / `Main.recipe` akses
    - Lokasi: `CraftingGUI`, `MagicCache`.
    - Fix: loop index; jangan LINQ kalau `GameArray` bermasalah.
28. `ItemSlot.Context` vanilla
    - Lokasi: UI custom.
    - Fix: konstanta int sendiri.
29. `Main.OnResolutionChanged`
    - Status: **ada** di BL (`Main.OnResolutionChanged` event). Bukan blocker; tetap dicek saat UI resize.

## 8. Catatan verifikasi dan koreksi asumsi

- **`Language.GetText` ternyata ada** di BunnyLoader (`Language.GetText(string)`), jadi `BaseStorageCore.Tooltip` tidak perlu diganti hanya karena API ini.
- **`Main.OnResolutionChanged` ternyata ada** sebagai event `Action<Vector2>`; bukan blocker.
- **`Main.craftingHide` ada**, jadi pengganti `hidePlayerCraftingMenu` jelas.
- **`SoundID` adalah `int`**, bukan `SoundStyle`; karena itu `ref SoundID.X` tidak valid. Pakai overload `PlaySound(int, Vector2)`.
- **`RecipeGroup.Contains(int)` ada** dan cukup untuk pengecekan; yang tidak ada adalah akses typed ke `recipeGroups`/`ValidItems` dan `RecipeGroupID`.
- **`TileEntity.TryGet<T>` ada** (dua overload), jadi pengganti `ByPosition` jelas.
- **`ItemIO.Save/Load` memanggil `ModItem.SaveData/LoadData`** lewat JSON (`ItemIO.cs:16,55`; `ItemLoader.cs:611,630`), jadi data item core/mod tersimpan. Tapi `ItemIO.Send` tidak menulis data mod.
- **`Tile.TileFrameX/Y`, `TileType`, `HasTile` ada** di BL, jadi kode frame tile tidak perlu diubah.
- **`TileDrawing.IsVisible`, `SmartInteractScanSettings`, `ModTile.HighlightTexture`, `ModTile.GetItemDrops`, `NetMessage.SendTileSquare`, `TileChangeType` ada**.
- **`IValidateAtPostSetupContent`/`LateTypeValidator` bukan API native**; hanya interface/helper Magic Storage. Kalau tidak dipakai, bisa dibuang.
- **Tidak ada compile/build yang dijalankan.** Klaim "compile blocker" di atas adalah klasifikasi dari signature API, bukan error compiler nyata. Saat implementasi, urutan P0 harus diverifikasi dengan build pertama.

## 9. Kesimpulan

Core storage Magic Storage 2025.7 **bisa diport** ke BunnyLoader dengan tiga syarat:

1. Ganti semua akses tile entity typed (`ByPosition`/`ByID`) ke `TileEntity.TryGet`, dan adaptasi `ModTile.ItemType` ke `GetItemDrops`/`KillTile`.
2. Perbaiki serialisasi `Point16` di `TEStorageComponent` dan `TEStorageCenter`; tanpa ini, world save/load akan gagal atau network komponen hilang.
3. Ganti UI dan networking: UI custom minimal, `NetHelper` stub untuk single-player, dan buang `Ionic.Zlib`/`NetCompression` atau ganti `System.IO.Compression`.

Item storage, resep, tier, dan operasi deposit/withdraw sendiri tidak punya blocker konseptual. Yang paling berisiko adalah save/load `Point16`, perbedaan API `RecipeGroup`, dan UI yang sangat terikat `SerousCommonLib`.
