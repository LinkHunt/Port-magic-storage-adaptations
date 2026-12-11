"""Menu interaktif: deteksi otomatis .zip/.bl di /storage/emulated/0 lalu pilih nomor."""
from __future__ import annotations

import json
import os
import shutil
import sys
import time

from . import cli
from .common import TOOL_NAME, TOOL_VERSION
from .loader import InputError
from .structure import render_tree

DEFAULT_ROOTS = ["/storage/emulated/0", os.path.expanduser("~/storage/shared")]
SKIP = {"android", "lost.dir", "miui", "tencent"}
EXTS = (".zip", ".bl")
PAGE = 15
CONF = os.path.expanduser("~/.config/api_extractor/config.json")


def _c(code, s):
    return "\033[%sm%s\033[0m" % (code, s) if sys.stdout.isatty() else s


def load_conf():
    try:
        with open(CONF, encoding="utf-8") as f:
            return json.load(f)
    except Exception:
        return {}


def save_conf(d):
    try:
        os.makedirs(os.path.dirname(CONF), exist_ok=True)
        with open(CONF, "w", encoding="utf-8") as f:
            json.dump(d, f, indent=1)
    except OSError:
        pass


def human(n):
    for u in ("B", "KB", "MB", "GB"):
        if n < 1024 or u == "GB":
            return ("%d %s" % (n, u)) if u == "B" else ("%.1f %s" % (n, u))
        n /= 1024.0


def scan(root, max_depth=5, budget=20.0):
    """Cari .zip/.bl di bawah root (skip folder tersembunyi & Android/)."""
    found, t0, stack = [], time.time(), [(root, 0)]
    while stack:
        d, depth = stack.pop()
        if time.time() - t0 > budget:
            break
        try:
            with os.scandir(d) as it:
                for e in it:
                    try:
                        if e.is_dir(follow_symlinks=False):
                            if depth < max_depth and not e.name.startswith(".") and e.name.lower() not in SKIP:
                                stack.append((e.path, depth + 1))
                        elif e.name.lower().endswith(EXTS) and e.is_file(follow_symlinks=False):
                            st = e.stat()
                            found.append((e.path, st.st_size, st.st_mtime))
                    except OSError:
                        continue
        except OSError:
            continue
    found.sort(key=lambda x: -x[2])
    return found


def pick_root(conf):
    env = os.environ.get("API_EXTRACTOR_ROOT")
    for r in ([env] if env else []) + ([conf["root"]] if conf.get("root") else []) + DEFAULT_ROOTS:
        if r and os.path.isdir(r):
            return r
    return None


def short(path, root, width):
    rel = os.path.relpath(path, root)
    if len(rel) > width:
        rel = "…" + rel[-(width - 1):]
    return rel


def ask(prompt):
    try:
        return input(prompt).strip()
    except (EOFError, KeyboardInterrupt):
        print()
        return "q"


def action_menu(path, conf):
    """Return True jika kembali ke daftar."""
    stem = os.path.basename(os.path.normpath(path)).replace(".", "_")  # contoh.zip != contoh.bl
    root = pick_root(conf) or os.getcwd()
    out_root = conf.get("output_root") or os.path.join(root, "api_extractor_out")
    outdir = os.path.join(out_root, stem)
    while True:
        print("\n" + _c("1", "File: ") + path)
        print("  1) Analisis lengkap (semua JSON + API_REPORT.md)")
        print("  2) Lihat struktur (tree)")
        print("  3) Hooks saja")
        print("  4) API usage saja")
        print("  5) Registrations saja")
        print("  6) Analisis DLL")
        print("  7) Bandingkan dengan folder API (--compare)%s" % ("  [terakhir: %s]" % conf["compare"] if conf.get("compare") else ""))
        print("  8) Laporan Markdown saja")
        print("  0) Kembali")
        c = ask("Pilih> ")
        if c in ("0", "q", ""):
            return True
        kw = {"output": outdir}
        if c == "1":
            pass
        elif c == "2":
            kw["tree"] = True
        elif c == "3":
            kw["hooks"] = True
        elif c == "4":
            kw["api"] = True
        elif c == "5":
            kw["registrations"] = True
        elif c == "6":
            kw["dll"] = True
        elif c == "7":
            cp = ask("Path folder/file referensi API [%s]: " % conf.get("compare", "")) or conf.get("compare")
            if not cp:
                continue
            kw["compare"] = os.path.expanduser(cp)
            kw["api"] = True
            conf["compare"] = cp
            save_conf(conf)
        elif c == "8":
            kw["report"] = True
        else:
            print("Pilihan tidak valid.")
            continue
        try:
            res, od, written = cli.run(path, cli.make_opts(**kw))
        except InputError as ex:
            print(_c("31", "ERROR: %s" % ex))
            ask("Enter untuk lanjut...")
            continue
        except Exception as ex:
            print(_c("31", "ERROR tak terduga: %s: %s" % (type(ex).__name__, ex)))
            ask("Enter untuk lanjut...")
            continue
        print()
        for line in cli.summary_lines(res):
            print("  " + line)
        if written:
            print(_c("32", "Hasil (%d file) di: %s" % (len(written), od)))
        ask("Enter untuk lanjut...")


def run_menu():
    conf = load_conf()
    root = pick_root(conf)
    if not root:
        print("Folder penyimpanan tidak bisa diakses. Di Termux jalankan dulu:  termux-setup-storage")
        print("Atau set folder lain:  API_EXTRACTOR_ROOT=/path api_extractor")
        return 1
    files, flt, page = None, "", 0
    while True:
        if files is None:
            print("Memindai %s ..." % root)
            files = scan(root)
        view = [f for f in files if flt.lower() in f[0].lower()]
        pages = max(1, (len(view) + PAGE - 1) // PAGE)
        page = min(page, pages - 1)
        width = max(20, shutil.get_terminal_size((60, 20)).columns - 28)
        print("\n" + _c("1;36", "%s %s" % (TOOL_NAME, TOOL_VERSION)))
        print("Folder: %s   (%d file%s)  halaman %d/%d" % (root, len(view), ", filter '%s'" % flt if flt else "", page + 1, pages))
        if not view:
            print("  (tidak ada file .zip / .bl ditemukan)")
        for i, (p, size, mt) in enumerate(view[page * PAGE:(page + 1) * PAGE], page * PAGE + 1):
            print("%3d. %-*s %9s  %s" % (i, width, short(p, root, width), human(size), time.strftime("%Y-%m-%d", time.localtime(mt))))
        print(_c("2", "[nomor]=pilih  n/p=halaman  f=filter  r=scan ulang  m=path manual  d=ganti folder  q=keluar"))
        c = ask("> ")
        if c in ("q", "quit", "exit"):
            return 0
        if c == "n":
            page = min(page + 1, pages - 1)
        elif c == "p":
            page = max(page - 1, 0)
        elif c == "r":
            files = None
        elif c.startswith("f"):
            flt = c[1:].strip() if len(c) > 1 else ask("Filter nama: ")
            page = 0
        elif c == "m":
            p = os.path.expanduser(ask("Path file/folder: "))
            if p:
                action_menu(p, conf)
        elif c == "d":
            nd = os.path.expanduser(ask("Folder yang dipindai: "))
            if os.path.isdir(nd):
                root, conf["root"], files, page = nd, nd, None, 0
                save_conf(conf)
            else:
                print("Bukan folder.")
        elif c.isdigit() and 1 <= int(c) <= len(view):
            action_menu(view[int(c) - 1][0], conf)
        elif c:
            print("Perintah tidak dikenal.")
