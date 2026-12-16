# NEXT_STEPS.md

## Target kerangka mod (jangan disentuh oleh agent)
`/storage/emulated/0/Android/data/com.bunnyloader.potatolabs/files/ModSources/magicstoragerework/`

Pemilik akan membuat kerangka mod kosong lewat BL Editor.

## Langkah teknis berikutnya (setelah kerangka ada)
1. Verifikasi runtime Phase 0 di device (TileEntity save/load, ItemIO full item, touch region block). 
2. Putuskan desain persistence MSR (TagCompound + ItemIO.Save/Load + safe-load wrapper).
3. Putuskan strategi porting untuk entanglement out-of-scope di source original.
4. Implementasi fondasi: StorageHeart + StorageUnit + save/load.
5. Network scan/resolve.
6. Storage Access UI.
7. Crafting Unit.
8. Storage Upgrade.
9. Test matrix lengkap (compile/in-game/save-load/edge case/mobile touch).

## Yang tidak boleh dilakukan dulu
- Jangan copy UI admin mentah.
- Jangan pakai ItemStore admin sebagai format final.
- Jangan tambah fitur di luar 5 komponen inti.
