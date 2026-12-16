# NETWORK_SYSTEM.md

## Original
Graph component (`TEStorageComponent`/center/heart) dengan link/unlink/search-refresh.

## Admin reference
Flood-fill tile scan (`NetworkScan`) + resolve owner (`NetworkAccess`), valid saat tepat 1 heart.

## Risiko
- Stale reference / rebuild tidak lengkap.
- Multi-heart/no-heart.
- Setelah load harus rekonstruksi benar.

## MSR
Pilih pendekatan paling aman yang bisa diverifikasi; jangan klaim aman tanpa test place/break/load.
