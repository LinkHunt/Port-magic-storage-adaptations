# UI_SYSTEM.md

## Kebutuhan
- Inventory view, deposit, withdraw, search, filter, sort.
- Crafting UI untuk Crafting Unit.
- Touch-friendly, tidak tembus ke kontrol game.
- Aset original sebagai referensi.

## Bukti
- BunnyLoader source: `UIInput.Capture()` memanggil `UserInterface.RegisterRegions()`; `GUIInputRegionManager.RegisterInputRegion` dipakai.
- Admin: `StorageSystem.BlockTouchUnder()` mendaftar region manual.

## Batasan
- Deklarasi `GUIInputRegionManager` tidak ditemukan di API ref lokal.
- `UiScale` admin bukan API resmi.
- Perlu uji runtime di device.
