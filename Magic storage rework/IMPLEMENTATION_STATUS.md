# IMPLEMENTATION_STATUS.md

## Status saat ini
**Belum ada implementasi gameplay MSR.** Tahap ini hanya persiapan repo, seleksi source/audit, dan dokumentasi.

## Checklist

| Area | Status | Catatan |
|---|---|---|
| Repo workspace MSR | Done (docs) | Struktur docs dibuat |
| Salinan source original terpilih | Done (selektif) | Lihat `Magic storage source code/SOURCE_SELECTION.md` |
| Salinan admin reference terpilih | Done (selektif) | Lihat `Magic storage source code/admin-reference/` |
| Source audit | Done (statis) | `audits/SOURCE_AUDIT.md` |
| Phase 0 capability audit | Done (statis) | `audits/PHASE0_CAPABILITY_REPORT.md` |
| Admin reference audit | Done (statis) | `audits/ADMIN_REFERENCE_AUDIT.md` |
| Mapping source -> MSR | Draft | `SOURCE_MAP.md` (ada item NEEDS INVESTIGATION) |
| Kerangka mod ModSources | NOT DONE (by design) | Harus dibuat manual lewat BL Editor oleh pemilik |
| Implementasi Storage Heart/Unit | NOT STARTED | - |
| Implementasi Save/Load | NOT STARTED | Blocker: runtime test Phase 0 belum |
| Implementasi Network | NOT STARTED | - |
| Implementasi Storage Access UI | NOT STARTED | - |
| Implementasi Crafting | NOT STARTED | - |
| Implementasi Upgrade | NOT STARTED | - |
| Test in-game/save-load | NOT STARTED | - |

## Gap kritis sebelum coding
1. Verifikasi runtime `ItemIO.Save/Load` + `ModTileEntity.SaveData/LoadData` di BunnyLoader target (world save/load nyata).
2. Verifikasi touch input region memblokir joystick/tombol game di device.
3. Keputusan format safe-load untuk item rusak/mod missing.
4. Konfirmasi dependency file original yang masih NEEDS INVESTIGATION (StoragePlayer/MagicStorageConfig/entanglement out-of-scope).
