"""Pembuka input (.bl/.zip/.cs/.dll/folder). Semua dibaca READ-ONLY dan di memori:
isi arsip tidak pernah diekstrak ke disk, jadi aman dari zip-slip dan input tidak berubah."""
from __future__ import annotations

import os
import zipfile

from .common import decode_text

MAX_FILE = 100 * 1024 * 1024
MAX_ENTRIES = 50000
MAX_TOTAL = 2 * 1024 ** 3
SKIP_DIRS = {".git", "node_modules", "__pycache__"}


class InputError(Exception):
    """Input rusak / format tidak dikenal (pesan sudah ramah pengguna)."""


class Entry:
    def __init__(self, path, size, reader):
        self.path = path
        self.size = size
        self._reader = reader

    @property
    def ext(self):
        return os.path.splitext(self.path)[1].lower()

    def read(self):
        if self.size > MAX_FILE:
            raise InputError("File terlalu besar untuk dibaca (%d byte): %s" % (self.size, self.path))
        try:
            return self._reader()
        except InputError:
            raise
        except Exception as ex:  # zip rusak, terenkripsi, metode kompresi tak didukung, dll.
            raise InputError("Gagal membaca '%s': %s: %s" % (self.path, type(ex).__name__, ex))

    def text(self):
        return decode_text(self.read())


class Source:
    def __init__(self, kind, path):
        self.kind = kind
        self.path = path
        self.name = os.path.basename(os.path.normpath(path))
        self.entries = []
        self.dirs = set()
        self.warnings = []
        self._zf = None

    def close(self):
        if self._zf:
            try:
                self._zf.close()
            except Exception:
                pass


def _norm(p):
    p = p.replace("\\", "/")
    while p.startswith("./") or p.startswith("/"):
        p = p[2:] if p.startswith("./") else p[1:]
    return p


def _zip_source(path, kind):
    src = Source(kind, path)
    try:
        zf = zipfile.ZipFile(path)
    except zipfile.BadZipFile as ex:
        raise InputError("Arsip rusak (BadZipFile): %s" % ex)
    src._zf = zf
    infos = zf.infolist()
    if len(infos) > MAX_ENTRIES:
        raise InputError("Arsip punya terlalu banyak entri (%d)." % len(infos))
    if sum(i.file_size for i in infos) > MAX_TOTAL:
        raise InputError("Ukuran total terdekompresi terlalu besar (kemungkinan zip bomb).")
    for info in infos:
        name = _norm(info.filename)
        if ".." in name.split("/"):
            src.warnings.append("Path mencurigakan di arsip (tidak diekstrak): %s" % info.filename)
        if info.filename.endswith("/"):
            src.dirs.add(name.rstrip("/"))
            continue
        if info.flag_bits & 1:
            src.warnings.append("Entri terenkripsi, tidak bisa dibaca: %s" % name)
        src.entries.append(Entry(name, info.file_size, (lambda i=info: zf.read(i))))
    return src


def _dir_source(path):
    src = Source("dir", path)
    root = os.path.abspath(path)
    n = 0
    for dp, dns, fns in os.walk(root, followlinks=False):
        dns[:] = sorted(d for d in dns if d not in SKIP_DIRS and not os.path.islink(os.path.join(dp, d)))
        rel_d = os.path.relpath(dp, root).replace(os.sep, "/")
        if rel_d != ".":
            src.dirs.add(rel_d)
        for fn in sorted(fns):
            full = os.path.join(dp, fn)
            if os.path.islink(full):
                src.warnings.append("Symlink dilewati: %s" % full)
                continue
            try:
                size = os.path.getsize(full)
            except OSError:
                continue
            n += 1
            if n > MAX_ENTRIES:
                raise InputError("Folder punya terlalu banyak file (> %d)." % MAX_ENTRIES)
            rel = os.path.relpath(full, root).replace(os.sep, "/")
            src.entries.append(Entry(rel, size, (lambda p=full: open(p, "rb").read())))
    return src


def _file_source(path, kind):
    src = Source(kind, path)
    src.entries.append(Entry(os.path.basename(path), os.path.getsize(path),
                             lambda: open(path, "rb").read()))
    return src


def open_source(path):
    if not os.path.exists(path):
        raise InputError("Input tidak ditemukan: %s" % path)
    if os.path.isdir(path):
        return _dir_source(path)
    try:
        with open(path, "rb") as f:
            head = f.read(16)
    except OSError as ex:
        raise InputError("Tidak bisa membuka input: %s" % ex)
    ext = os.path.splitext(path)[1].lower()
    if ext == ".cs":
        return _file_source(path, "cs")
    if zipfile.is_zipfile(path):
        return _zip_source(path, "bl" if ext == ".bl" else "zip")
    if head[:2] == b"MZ":
        return _file_source(path, "dll")
    if head[:2] == b"PK":
        raise InputError("Arsip ZIP rusak atau terpotong (header 'PK' ada, tetapi daftar isi tidak bisa dibaca).")
    if ext == ".bl":
        raise InputError(
            "File .bl ini bukan ZIP (magic bytes: %s). Format .bl lain belum didukung - "
            "kirim contoh header-nya agar parser bisa ditambah." % head[:8].hex())
    if ext == ".dll":
        raise InputError("File .dll tidak diawali header PE ('MZ'); kemungkinan rusak.")
    raise InputError("Format tidak dikenal (%s, magic: %s). Didukung: .bl .zip .cs .dll atau folder."
                     % (ext or "tanpa ekstensi", head[:8].hex()))
