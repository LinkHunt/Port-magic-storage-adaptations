#!/usr/bin/env sh
# Pasang perintah `api_extractor` di Termux (symlink ke folder ini - jangan hapus folder ini).
set -e
DIR="$(cd "$(dirname "$0")" && pwd)"
BIN="${PREFIX:-/data/data/com.termux/files/usr}/bin"
command -v python3 >/dev/null 2>&1 || { echo "Python belum ada. Jalankan: pkg install python"; exit 1; }
mkdir -p "$BIN"
chmod +x "$DIR/api_extractor" "$DIR/modding_extractor.py"
ln -sf "$DIR/api_extractor" "$BIN/api_extractor"
echo "Terpasang: $BIN/api_extractor"
[ -d /storage/emulated/0 ] && [ -r /storage/emulated/0 ] || echo "Catatan: jalankan 'termux-setup-storage' agar /storage/emulated/0 bisa dibaca."
echo "Coba ketik: api_extractor"
