"""CLI Modding API Extractor."""
from __future__ import annotations

import argparse
import os
import sys
import traceback
from types import SimpleNamespace

from . import pipeline
from .common import TOOL_NAME, TOOL_VERSION
from .loader import InputError
from .structure import render_tree

EPILOG = """contoh:
  modding_extractor.py mod.bl                      ekstrak semuanya ke ./extracted
  modding_extractor.py mod.zip -o ./hasil          pilih folder output
  modding_extractor.py ./source_folder             folder source C#
  modding_extractor.py mod.dll                     metadata DLL saja
  modding_extractor.py mod.bl --tree               tampilkan struktur (tidak menulis file)
  modding_extractor.py mod.bl --hooks              hanya hooks
  modding_extractor.py mod.bl --compare ./BunnyLoader-API
  modding_extractor.py mod.bl --report             hanya API_REPORT.md
  modding_extractor.py                             tanpa argumen: menu interaktif (sama dengan `api_extractor`)

catatan: analisis statis; kode mod tidak pernah dijalankan dan input tidak pernah diubah.
Arsip (.bl/.zip) dibaca langsung di memori, tidak diekstrak ke disk.
"""


def make_opts(**kw):
    d = dict(output=None, compare=None, tree=False, hooks=False, api=False, registrations=False, dll=False,
             report=False, decompile=False, quiet=False, debug=False)
    d.update(kw)
    return SimpleNamespace(**d)


def build_parser():
    p = argparse.ArgumentParser(
        prog="modding_extractor.py", formatter_class=argparse.RawDescriptionHelpFormatter,
        description="%s %s - ekstrak API usage, hooks, registrasi, lifecycle, dependency, dan metadata DLL "
                    "dari mod Terraria BunnyLoader (.bl/.zip/.cs/folder/.dll)." % (TOOL_NAME, TOOL_VERSION),
        epilog=EPILOG)
    p.add_argument("input", nargs="?", help="file .bl/.zip/.cs/.dll atau folder source C#")
    p.add_argument("-o", "--output", metavar="DIR", help="folder hasil (default: ./extracted)")
    g = p.add_argument_group("mode analisis (tanpa flag = semua)")
    g.add_argument("--tree", action="store_true", help="tampilkan struktur mod (tidak menulis file)")
    g.add_argument("--hooks", action="store_true", help="hanya ekstrak hooks -> hooks.json")
    g.add_argument("--api", action="store_true", help="hanya API usage -> api_usage.json")
    g.add_argument("--registrations", action="store_true", help="hanya registrasi -> registrations.json")
    g.add_argument("--dll", action="store_true", help="analisis metadata DLL -> dll_analysis.json")
    g.add_argument("--compare", metavar="PATH",
                   help="bandingkan API usage dengan referensi (folder/file .cs/.dll/teks) -> compatibility.json")
    g.add_argument("--report", action="store_true", help="buat laporan Markdown API_REPORT.md")
    g.add_argument("--decompile", action="store_true",
                   help="opsional: decompile DLL dengan ilspycmd bila terpasang (hasil bukan source asli)")
    p.add_argument("-q", "--quiet", action="store_true", help="kurangi output konsol")
    p.add_argument("--debug", action="store_true", help="tampilkan traceback saat error")
    p.add_argument("--menu", action="store_true", help="buka menu interaktif")
    p.add_argument("--version", action="version", version="%s %s" % (TOOL_NAME, TOOL_VERSION))
    return p


def _inside(child, parent):
    c, p = os.path.abspath(child), os.path.abspath(parent)
    return c == p or c.startswith(p + os.sep)


def run(path, opts, out=print):
    """Jalankan analisis sesuai opts. Return (res, outdir, files_written)."""
    outdir = os.path.abspath(opts.output or "extracted")
    if _inside(outdir, path) and os.path.isdir(path):
        raise InputError("Folder output tidak boleh berada di dalam folder input (input tidak boleh diubah). "
                         "Pakai -o ke lokasi lain.")
    if os.path.abspath(path) == outdir:
        raise InputError("Output sama dengan input.")
    res = pipeline.analyze(path, opts)
    written = []
    if opts.tree and res.get("structure"):
        out(render_tree(res["_source"]))
    if res["_write"]:
        written += pipeline.write_outputs(res, outdir)
    full = not any([opts.tree, opts.hooks, opts.api, opts.registrations, opts.dll])
    if opts.report or full:
        written.append(pipeline.write_report(res, outdir))
    res["_source"].close()
    return res, outdir, written


def summary_lines(res):
    L = []
    if res.get("structure"):
        s = res["structure"]["summary"]
        L.append("File: %d (%s)" % (s["files"], ", ".join("%s=%d" % kv for kv in s["by_category"].items())))
    for key, label in (("classes", "class"), ("lifecycle", "lifecycle"), ("registrations", "registrasi")):
        if res.get(key):
            L.append("%s: %d (verified %d / dugaan %d)" % (label, res[key]["summary"]["total"],
                                                            res[key]["summary"]["verified"], res[key]["summary"]["unverified"]))
    if res.get("hooks"):
        L.append("hooks: %d %s" % (res["hooks"]["summary"]["total"], res["hooks"]["summary"].get("by_kind", {})))
    if res.get("api_usage"):
        s = res["api_usage"]["summary"]
        L.append("API usage: %d kemunculan, %d unik" % (s["occurrences"], s["unique_apis"]))
    if res.get("dll_analysis"):
        L.append("DLL: %d" % res["dll_analysis"]["dll_count"])
    if res.get("compatibility"):
        s = res["compatibility"]["summary"]
        L.append("Compat: MATCH %d, MISMATCH? %d, MISSING %d, UNKNOWN %d" % (
            s["MATCH"], s["POSSIBLE MISMATCH"], s["MISSING"], s["UNKNOWN"]))
    if res["_errors"]:
        L.append("Peringatan/error: %d (lihat API_REPORT.md)" % len(res["_errors"]))
    return L


def main(argv=None):
    args = build_parser().parse_args(argv)
    if args.menu or (not args.input and sys.stdin.isatty()):
        from .menu import run_menu
        return run_menu()
    if not args.input:
        build_parser().print_help()
        return 2
    try:
        res, outdir, written = run(args.input, args)
    except InputError as ex:
        print("ERROR: %s" % ex, file=sys.stderr)
        return 2
    except KeyboardInterrupt:
        print("Dibatalkan.", file=sys.stderr)
        return 130
    except Exception as ex:
        print("ERROR tak terduga: %s: %s (jalankan dengan --debug untuk detail)" % (type(ex).__name__, ex), file=sys.stderr)
        if args.debug:
            traceback.print_exc()
        return 1
    if not args.quiet:
        for line in summary_lines(res):
            print(line)
        if written:
            print("Hasil (%d file) di: %s" % (len(written), outdir))
    return 0
