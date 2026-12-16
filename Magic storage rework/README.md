# Magic Storage Reworked (MSR)

Workspace persiapan untuk adaptasi Magic Storage (scope Lite) ke BunnyLoader.

## Status
- **Tahap saat ini:** persiapan repository + audit. **Belum ada implementasi gameplay.**
- Source original dan referensi admin disalin/diseleksi untuk audit.
- Laporan audit: `audits/SOURCE_AUDIT.md`, `audits/PHASE0_CAPABILITY_REPORT.md`, `audits/ADMIN_REFERENCE_AUDIT.md`.

## Target
- BunnyLoader
- Single-player
- 5 komponen inti: Storage Heart, Crafting Unit, Storage Access, Connector Pipe, Storage Upgrade
- Perilaku gameplay sedekat mungkin dengan Magic Storage original selama didukung BunnyLoader.

## Lokasi kerangka mod (target, BELUM dibuat oleh repo ini)
`/storage/emulated/0/Android/data/com.bunnyloader.potatolabs/files/ModSources/magicstoragerework/`

Kerangka mod kosong akan dibuat manual oleh pemilik lewat BL Editor. Repo ini **tidak** membuat/mengubah isi `ModSources`.

## Isi penting
- `Magic storage source code/original/` — salinan selektif source+aset original yang relevan untuk scope MSR.
- `Magic storage source code/admin-reference/` — salinan selektif file referensi dari admin `magicstorage.bl`.
- `Magic storage source code/SOURCE_SELECTION.md` — aturan seleksi/pengecualian.
- `Magic storage rework/` — dokumen requirement, arsitektur, mapping, test plan, keputusan, audit.
