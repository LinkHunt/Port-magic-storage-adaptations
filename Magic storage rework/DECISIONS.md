# DECISIONS.md

| # | Keputusan | Alasan / Bukti | Status |
|---|---|---|---|
| D1 | Scope MSR = 5 komponen inti saja (Heart, Crafting Unit, Storage Access, Connector Pipe, Storage Upgrade) + Storage Unit sebagai fondasi | Instruksi proyek; selaras dengan SOURCE_AUDIT | FINAL (scope) |
| D2 | Single-player only, BunnyLoader target | Instruksi proyek | FINAL |
| D3 | Jangan pakai admin `ItemStore` (id/prefix/stack) sebagai format final | Tidak menyimpan ModItem/GlobalItem/custom data; Phase 0 menunjukkan `ItemIO.Save/Load` tersedia di source BunnyLoader | FINAL |
| D4 | Dasar persistensi item = `ItemIO.Save/Load` (TagCompound) | VERIFIED source (`Terraria/ModLoader/IO/ItemIO.cs`, `ItemLoader.cs`), belum runtime-tested | FINAL (design), UNTESTED runtime |
| D5 | Butuh wrapper safe-load (try/catch + fallback) | BunnyLoader tidak punya `SafelyLoadItem` setara original; Phase 0 | FINAL (design) |
| D6 | Jangan andalkan cloud save untuk data TileEntity mod | `TileEntityHooks.Save()` skip saat `useCloudSaving` (Phase 0) | FINAL (risk note) |
| D7 | UI: utamakan UIState/UIElement agar auto-register input region; manual RegisterInputRegion untuk custom draw | Bukti `UIInput.cs` / `UserInterface.cs` BunnyLoader source | DRAFT (perlu runtime touch test) |
| D8 | Jangan pakai `UiScale` admin sebagai API resmi | Tidak ditemukan di BunnyLoader source/API; helper admin-only | FINAL |
| D9 | Source original tidak diubah; salinan selektif untuk referensi | Instruksi proyek | FINAL |
| D10 | Kerangka mod ModSources dibuat manual lewat BL Editor oleh pemilik | Instruksi proyek | FINAL |
| D11 | Remote/Decrafting/Environment/Security/Creative/NPC/Multiplayer tidak masuk repo implementasi MSR | Out of scope | FINAL |
| D12 | File original yang ter-entangle dengan fitur out-of-scope ditandai NEEDS INVESTIGATION, bukan diubah | Tidak boleh ubah source; porting butuh keputusan saat implementasi | DRAFT |
