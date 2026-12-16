# ITEM_PERSISTENCE.md

## Wajib
Identity, stack, prefix, ModItem data, GlobalItem data harus dipertahankan bila didukung.

## Bukti Phase 0
- BunnyLoader source punya `ItemIO.Save/Load` dan pemanggilan `ModItem.SaveData/LoadData` + `GlobalItem.SaveData/LoadData`.
- TileEntity save/load dipanggil oleh TileEntityHooks saat world save/load lokal.

## Risiko
- Runtime belum diuji.
- Cloud save TileEntity mod dilewati oleh BunnyLoader.
- Perlu safe-load wrapper agar satu item rusak tidak menggagalkan seluruh unit.
