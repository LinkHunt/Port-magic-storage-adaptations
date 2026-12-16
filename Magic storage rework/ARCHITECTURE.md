# ARCHITECTURE.md (draft)

## Prinsip
- Modular, pisah tanggung jawab.
- Jangan simpan inventory sama di dua tempat.
- Source original = referensi perilaku; admin = referensi pola BunnyLoader.

## Modul target (MSR)
- `Storage/` — model item slot, operasi insert/extract/compact, validasi kapasitas.
- `Persistence/` — serialisasi/deserialisasi item via `ItemIO.Save/Load` + wrapper safe-load.
- `Networking/` (local graph) — scan/resolve komponen terhubung, validasi 1 heart, rebuild setelah load/perubahan tile.
- `Components/` atau `Tiles/`+`TileEntities/` — StorageHeart, StorageUnit, StorageAccess, CraftingUnit, StorageConnector.
- `Crafting/` — query recipe, cek bahan dari seluruh network, konsumsi atomik/rollback.
- `UI/` — Storage Access UI (inventory/deposit/withdraw/search/filter/sort) + Crafting UI scope-lite.
- `Systems/` — hook/load/save lifecycle, input region registration.

## Batasan arsitektur (dari audit)
- Format save final harus item penuh (`ItemIO.Save/Load`), bukan ID/prefix/stack saja.
- `ModTileEntity.SaveData/LoadData` terbukti dipanggil di source BunnyLoader, tapi runtime UNTESTED.
- Cloud save world melewati save TileEntity mod (source BunnyLoader) -> risiko data loss.
- UI touch: pakai auto-register `UIState/UIElement`; manual region hanya jika perlu.

## Catatan
Belum ada kode gameplay. Detail kelas/nama file implementasi final ditentukan saat fase implementasi setelah verifikasi runtime.
