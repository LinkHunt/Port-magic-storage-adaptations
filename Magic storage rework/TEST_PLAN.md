# TEST_PLAN.md

## Prinsip
Fitur tidak dianggap selesai hanya karena compile. Butuh build + in-game + save/load + edge case.

## Phase 0 (sebelum implementasi)
- [ ] Spike: ModTileEntity `SaveData/LoadData` benar dipanggil saat world save/load lokal (bukan cloud).
- [ ] Spike: `ItemIO.Save/Load` untuk item vanilla + prefixed + modded + ModItem/GlobalItem custom data.
- [ ] Spike: touch region mencegah pass-through joystick/tombol.

## Storage foundation
- [ ] Place Heart/Unit/Connector/Access/Crafting/Upgrade items.
- [ ] Unit capacity sesuai tier.
- [ ] Break unit berisi ditolak (sesuai perilaku yang dipilih, harus aman).
- [ ] Upgrade unit tidak menghilangkan isi.

## Network
- [ ] Connect/disconnect komponen -> network resolve benar.
- [ ] Satu heart valid; multi-heart/no-heart ditangani.
- [ ] Setelah world reload, network tere konstruksi.

## Save/Load (release-critical)
- [ ] Vanilla stackable + non-stackable.
- [ ] Prefixed item.
- [ ] Modded item.
- [ ] Modded item dengan custom ModItem/GlobalItem data (jika ada).
- [ ] Save, exit menu, tutup game, buka lagi.
- [ ] Cek identity/stack/prefix/custom data.
- [ ] Withdraw setelah reload: tidak dup/loss.

## Storage Access
- [ ] Deposit/withdraw normal.
- [ ] Deposit saat penuh -> sisa tetap di inventory pemain.
- [ ] Search/filter/sort.

## Crafting
- [ ] Craft pakai bahan dari beberapa unit.
- [ ] Konsumsi bahan benar; tidak duplikasi/kehilangan saat gagal/partial.

## UI mobile
- [ ] Touch tidak tembus ke joystick/tombol.
- [ ] Layout usable di layar mobile.

## Bukti
Catat hasil sebagai: Implemented / Compiles / Tested in-game / Save-load verified / Fully verified.
