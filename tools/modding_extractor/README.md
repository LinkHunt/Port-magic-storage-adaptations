# Modding API Extractor

Tool Python untuk menganalisis mod Terraria **BunnyLoader** langsung di Termux (Android 11, ARM64):
manifest, struktur source, namespace/using, class, hooks, registrasi, lifecycle, API usage,
dependency, metadata DLL, resolusi tipe receiver dari source C#, dan perbandingan API.

Hanya butuh **Python standard library**. Tidak perlu PC, Java, Node.js, atau tool berat.
Analisis bersifat statis: **kode mod tidak pernah dijalankan** dan **file input tidak diubah**
(arsip .bl/.zip dibaca di memori, tidak diekstrak ke disk).

## Pasang (Termux)

```sh
pkg install python
termux-setup-storage          # sekali saja, agar /storage/emulated/0 terbaca
unzip modding-api-extractor.zip -d ~
cd ~/modding_extractor && sh install.sh
```

`install.sh` membuat perintah `api_extractor` (symlink; jangan hapus folder `modding_extractor`).

## Cara cepat: menu otomatis

```sh
api_extractor
```

Tool memindai `/storage/emulated/0/` (kedalaman 5 folder; `Android/` dan folder tersembunyi dilewati)
lalu menampilkan daftar bernomor `.zip` / `.bl`, terbaru di atas:

```
  1. Download/contoh.bl     340 KB  2026-12-09
  2. contoh.zip             1.2 MB  2026-12-08
```

Ketik nomor, lalu pilih aksi (analisis lengkap, tree, hooks, API, registrasi, DLL, compare, laporan).
Hasil disimpan di `/storage/emulated/0/api_extractor_out/<nama_file>/`.
Tombol: `n`/`p` halaman, `f` filter nama, `r` scan ulang, `m` path manual (bisa `.cs`, `.dll`, folder),
`d` ganti folder pindai, `q` keluar. Folder pindai bisa diganti dengan `API_EXTRACTOR_ROOT=/path api_extractor`.

## CLI

```sh
python modding_extractor.py mod.bl                       # semua -> ./extracted
python modding_extractor.py mod.zip -o ./hasil
python modding_extractor.py ./source_folder
python modding_extractor.py mod.dll
python modding_extractor.py mod.bl --tree                # hanya tampilkan struktur
python modding_extractor.py mod.bl --hooks               # hanya hooks.json
python modding_extractor.py mod.bl --api                 # hanya api_usage.json
python modding_extractor.py mod.bl --registrations
python modding_extractor.py mod.bl --dll [--decompile]
python modding_extractor.py mod.bl --compare ./BunnyLoader-API
python modding_extractor.py mod.bl --report              # hanya API_REPORT.md
python modding_extractor.py --help
```

`--compare` menerima folder/file referensi berisi `.cs` (dipindai strukturnya), `.dll` (metadata publik),
atau `.md/.txt/.json` (hanya pencocokan nama, confidence LOW).

## Output (`extracted/`)

`manifest.json`, `structure.json`, `namespaces.json`, `classes.json`, `hooks.json`, `registrations.json`,
`lifecycle.json`, `api_usage.json`, `dependencies.json`, `dll_analysis.json`, `compatibility.json`
(hanya dengan `--compare`), `source_map.json`, `API_REPORT.md`.

Setiap temuan punya bukti: `file`, `line`, `kind`/`category`, `snippet`, `confidence`.
Tiap JSON memisahkan `verified` (HIGH) dari `unverified` (MEDIUM/LOW).

| Confidence | Arti |
|---|---|
| HIGH | struktur sintaks jelas (deklarasi, `override`) atau metadata DLL langsung |
| MEDIUM | pola cukup kuat (mis. pemanggilan `Foo.Bar(...)`) |
| LOW | pencarian teks/regex, belum pasti |

## Aturan akurasi yang diterapkan

- API usage ≠ API definition; signature API eksternal selalu `UNKNOWN`.
- Hook hanya `override`/subscription/registrasi yang terstruktur; method bernama `On*`/`Update*` tanpa
  `override` hanya ditandai `possible_hook_by_name` (LOW).
- Class turunan tipe konten tidak dianggap otomatis teregistrasi (`registration_status`).
- Source Type Resolver menelusuri tipe receiver dari parameter, variabel lokal (`new`/deklarasi eksplisit), field/property, dan chained member access yang dapat diverifikasi dari source. Hasil inferensi disimpan sebagai evidence, bukan dianggap definisi API.\n- `--compare` memakai receiver type yang berhasil di-resolve untuk memeriksa member pada tipe referensi; jika receiver tidak bisa dibuktikan, hasil tetap UNKNOWN.
- Info yang tidak bisa diambil ditulis `UNKNOWN` / `NOT AVAILABLE`. Metadata DLL tidak diklaim sebagai hasil decompile.

## Batasan (jujur)

- Tidak ada AST C# penuh. Pemindai ringan: string interpolasi `$"{...}"` dan blok `#if` ganda bisa meleset/terhitung dobel;
  property vs field tidak dapat dibedakan (`member_access`).
- Format `.bl` diasumsikan ZIP (dideteksi dari isi, bukan ekstensi). Jika bukan ZIP, tool memberi pesan error jelas.
- Parser DLL diuji dengan assembly sintetis (`python tests/test_dll.py`), belum dengan DLL BunnyLoader asli.
- Signature di `dll_analysis.json` hanya jumlah parameter (`param_count`), tipe parameter belum didekode.

## Struktur project

```
modding_extractor.py   entry CLI        api_extractor   launcher menu       install.sh
extractor/  cli.py menu.py pipeline.py loader.py manifest.py structure.py csharp.py project.py
            analyzers.py (namespace/class/hooks/registrasi/lifecycle) api_usage.py source_types.py dll.py
            dependencies.py compat.py report.py common.py knowledge.py
tests/      make_test_dll.py test_dll.py        examples/   contoh hasil ekstraksi
```
