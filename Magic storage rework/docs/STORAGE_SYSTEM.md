# STORAGE_SYSTEM.md

## Scope
Storage Heart, Storage Unit, Storage Access, Connector Pipe, Storage Upgrade.

## Catatan dari source
- Original: `TEStorageHeart` mengagregasi unit terhubung; `TEStorageUnit` menyimpan `List<Item>` dan metadata; save/load memakai `ItemIO.Save` + `Utility.SafelyLoadItem`.
- Admin: `ItemStore`/`StorageGroup` sederhana (insert/extract/room/count) tapi persistensi tidak penuh.

## Keputusan MSR
- Gunakan perilaku original sebagai acuan.
- Jangan pakai format ItemStore admin untuk final save.
- Kapasitas/tier harus 1:1 original (perlu tabel final saat implementasi).
