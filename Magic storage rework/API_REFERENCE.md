# API_REFERENCE.md (Phase 0)

Sumber: BunnyLoader source (`/data/local/tmp/opencode/bl-csharp-src`) dan API ref (`/storage/emulated/0/Download/BunnyLoader-API`). Status runtime: UNTESTED kecuali disebut lain.

## Item / IO
- `Terraria.ModLoader.IO.ItemIO.Save(Item)` / `Load(TagCompound)` — VERIFIED source (`BunnyLoader .../IO/ItemIO.cs:7,38`).
- `ItemIO.Send/Receive` — hanya type/prefix/stack/favorited (`ItemIO.cs:62-76`), bukan full custom data.
- `TagCompound` / `TagIO` / `TagJson` — VERIFIED source.
- `ModItem.SaveData/LoadData(TagCompound)` — VERIFIED source (`ModItem.cs:289-291`), dipanggil oleh `ItemLoader.SavedText/LoadText`.
- `GlobalItem.SaveData/LoadData(Item,TagCompound)` — VERIFIED source (`GlobalItem.cs:26-27`).

## TileEntity
- `ModTileEntity.SaveData/LoadData/NetSend/NetReceive/IsTileValidForEntity` — VERIFIED source.
- Call site: `Core/TileEntityHooks.cs` hook `On_WorldFile.LoadWorld`/`InternalSaveWorld` -> `Load()`/`Save()`.
- Cloud save: dilewati (`TileEntityHooks.cs:336`) — batasan.
- `TileEntity.TryGet<T>(x,y,out T)` / `TileObjectData.TopLeft` — VERIFIED source.

## UI / Input mobile
- `GUIInputRegionManager.Instance.RegisterInputRegion(Rectangle)` — dipakai source BunnyLoader (`UI/UserInterface.cs`, `UIInput.cs`) dan admin; deklarasi tidak ditemukan di API ref lokal. **PARTIALLY VERIFIED**.
- Auto region: `UIInput.Capture()` -> `UserInterface.RegisterRegions()` untuk child UIState.

## Tidak ditemukan / jangan diasumsikan
- `SafelyLoadItem`/`SafelyReadItem` helper tModLoader MagicStorage — NOT FOUND di BunnyLoader source.
- `UiScale.ToScreenRect` — NOT FOUND (helper admin).

## Aturan
Jangan mengarang API. Semua klaim baru harus punya bukti source/API/test.
