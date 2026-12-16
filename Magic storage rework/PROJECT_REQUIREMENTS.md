# PROJECT_REQUIREMENTS.md — Magic Storage Reworked (MSR)

## Identitas
- Nama: **Magic Storage Reworked (MSR)**
- Target: **BunnyLoader**, **single-player**
- Cakupan: adaptasi Magic Storage **Lite**
- Tujuan perilaku: sedekat mungkin dengan Magic Storage original selama didukung BunnyLoader.

## Lima komponen inti (hanya ini)
1. Storage Heart
2. Crafting Unit
3. Storage Access
4. Connector Pipe
5. Storage Upgrade

Fondasi sistem: Storage Heart + Storage Unit (Storage Unit diperlakukan sebagai fondasi yang diperlukan komponen inti).

## Tidak termasuk (out of scope)
- NPC
- Remote Storage
- Remote Crafting
- Multiplayer
- Fitur lain di luar lima komponen inti

## Persyaratan gameplay
- Storage capacity mengikuti model slot dan tier original.
- Crafting dapat mengambil bahan dari seluruh Storage Unit dalam jaringan yang terhubung.
- Storage Access mencakup: inventory view, deposit, withdraw, search, filtering, sorting.
- Connector Pipe mengikuti sistem jaringan original.
- Seluruh jenis dan efek Storage Upgrade original dipertahankan.
- Recipe dan progression mengikuti original.
- Jika storage penuh, item yang tidak muat tetap berada di inventory pemain.
- Mendukung item vanilla dan modded selama API BunnyLoader memungkinkan.

## Persistensi / Save-Load (kritis)
- Harus memperhatikan: item identity/type, stack, prefix, ModItem data, GlobalItem data, dan rekonstruksi jaringan.
- Gunakan `ItemIO.Save/Load` sebagai dasar penyimpanan item (hasil Phase 0, verified di source BunnyLoader; runtime belum diuji).
- **Jangan** menjadikan format admin `ItemStore` (hanya ID/prefix/stack) sebagai format final MSR.
- Harus ada mekanisme safe-load agar data item rusak tidak menyebabkan seluruh storage gagal dimuat.
- Perhatikan risiko TileEntity invalid saat world load dan keterbatasan cloud save (TileEntity mod save dilewati saat cloud save; lihat Phase 0).
- Jangan menjanjikan kompatibilitas custom data sebelum diuji.

## UI
- Ramah layar sentuh.
- Menggunakan aset original sebagai referensi.
- Mencegah touch pass-through ke kontrol game.
- Utamakan UIState/UIElement untuk input region otomatis; uji touch pass-through pada perangkat.
- Mobile input region: baru terverifikasi sebagian (Phase 0).

## Arsitektur
- Modular (storage, networking, crafting, UI, persistence, systems terpisah sesuai tanggung jawab).
- Hindari menyimpan inventory yang sama di dua tempat (risiko duplikasi).

## Batasan klaim
- Status "VERIFIED/PARTIALLY VERIFIED/NOT FOUND/UNTESTED" mengikuti audit Phase 0/Source Audit.
- Tidak ada klaim runtime/in-game tanpa pengujian nyata.
