"""Orkestrasi analisis + penulisan output."""
from __future__ import annotations

import os
from collections import Counter

from . import analyzers, api_usage, compat, dependencies, structure
from .common import (TOOL_NAME, TOOL_VERSION, grouped, now_iso, wrap, write_json)
from .dll import analyze_dll_safe, try_decompile
from .loader import InputError, open_source
from .manifest import parse_manifests
from .project import Project
from .report import build_report

ALL_FILES = ["manifest", "structure", "namespaces", "classes", "hooks", "registrations", "lifecycle",
             "api_usage", "dependencies", "dll_analysis", "compatibility", "source_map"]


def plan(opts):
    """Tentukan bagian apa yang dihitung/ditulis dari flag CLI."""
    selective = any([opts.tree, opts.hooks, opts.api, opts.registrations, opts.dll])
    if opts.report and not selective:
        compute = set(ALL_FILES)
        write = set()
    elif selective:
        compute, write = set(), set()
        if opts.hooks:
            compute |= {"hooks"}; write |= {"hooks"}
        if opts.api:
            compute |= {"api_usage"}; write |= {"api_usage"}
        if opts.registrations:
            compute |= {"registrations"}; write |= {"registrations"}
        if opts.dll:
            compute |= {"dll_analysis"}; write |= {"dll_analysis"}
        if opts.tree:
            compute |= {"structure"}
        if opts.report:
            compute = set(ALL_FILES)
    else:
        compute = set(ALL_FILES) - {"compatibility"}
        write = set(compute)
    if opts.compare:
        compute |= {"api_usage", "compatibility"}
        write |= {"compatibility"}
    return compute, write


def analyze(path, opts, log=lambda m: None):
    src = open_source(path)
    compute, write = plan(opts)
    res = {"_meta": {"tool": TOOL_NAME, "version": TOOL_VERSION, "input": os.path.abspath(path),
                     "input_kind": src.kind, "generated_at": now_iso()},
           "_compute": compute, "_write": write, "_errors": [], "_source": src}

    def guard(name, fn):
        try:
            return fn()
        except InputError:
            raise
        except Exception as ex:
            res["_errors"].append("%s: %s: %s" % (name, type(ex).__name__, ex))
            return None

    try:
        need_project = bool(compute & {"hooks", "registrations", "lifecycle", "api_usage", "classes", "namespaces",
                                       "source_map", "dependencies", "compatibility"})
        proj = Project(src) if need_project else None
        res["_project"] = proj
        if proj:
            for e in proj.errors:
                res["_errors"].append("parse %s: %s" % (e["file"], e["error"]))
        if "manifest" in compute:
            res["manifest"] = guard("manifest", lambda: parse_manifests(src))
        if "structure" in compute:
            res["structure"] = guard("structure", lambda: structure.build_structure(src))
        if "namespaces" in compute:
            res["namespaces"] = guard("namespaces", lambda: analyzers.extract_namespaces(proj))
        if "classes" in compute:
            items = guard("classes", lambda: analyzers.extract_classes(proj)) or []
            res["classes"] = wrap(items, input_note="Prioritas: class terkait BunnyLoader/Terraria ModLoader di urutan atas.")
        if "hooks" in compute:
            items = guard("hooks", lambda: analyzers.extract_hooks(proj)) or []
            res["hooks"] = grouped(items, lambda i: i["category"], "by_category")
            res["hooks"]["summary"]["by_kind"] = dict(Counter(i["kind"] for i in items))
            res["hooks"]["_items"] = items
        if "registrations" in compute:
            r = guard("registrations", lambda: analyzers.extract_registrations(proj)) or ([], [])
            res["registrations"] = grouped(r[0], lambda i: i["category"], "by_kind", content_classes=r[1],
                                           content_classes_note="Turunan tipe konten BUKAN otomatis teregistrasi; lihat registration_status.")
        if "lifecycle" in compute:
            items = guard("lifecycle", lambda: analyzers.extract_lifecycle(proj)) or []
            res["lifecycle"] = grouped(items, lambda i: i["class_type"], "by_class_type")
            byfile = {}
            for it in items:
                byfile.setdefault(it["file"], []).append({k: it[k] for k in ("name", "owner", "line", "confidence", "is_override")})
            res["lifecycle"]["by_source_file"] = byfile
        occ = []
        if "api_usage" in compute:
            occ, trunc = guard("api_usage", lambda: api_usage.extract_api_usage(proj)) or ([], False)
            uniq, by_kind = api_usage.summarize_api(occ)
            res["api_usage"] = {"note": "Ini PENGGUNAAN API, bukan definisi. Signature external selalu UNKNOWN. "
                                        "Tidak ada AST: sebagian besar entri berasal dari pola regex (MEDIUM/LOW).",
                                "summary": {"occurrences": len(occ), "unique_apis": len(uniq), "by_kind": by_kind,
                                            "truncated": trunc},
                                "unique": uniq, "occurrences": occ}
        dlls = []
        if "dll_analysis" in compute:
            dres = []
            for e in src.entries:
                if e.ext == ".dll":
                    try:
                        data = e.read()
                    except InputError as ex:
                        dres.append({"file": e.path, "error": str(ex)})
                        continue
                    d = analyze_dll_safe(data, e.path)
                    if opts.decompile:
                        d["decompile"] = try_decompile(e.path, data, getattr(opts, "output", None) or "extracted")
                    dres.append(d)
            dlls = [d for d in dres if "referenced_assemblies" in d]
            res["dll_analysis"] = {"note": "Metadata assembly (bukan source). Decompile hanya via --decompile + ilspycmd (opsional).",
                                   "dll_count": len(dres), "dlls": dres,
                                   "status": "NOT AVAILABLE (tidak ada .dll di input)" if not dres else "OK"}
        if "dependencies" in compute:
            res["dependencies"] = guard("dependencies", lambda: dependencies.analyze_dependencies(
                src, proj, res.get("manifest") or parse_manifests(src), dlls))
        if "compatibility" in compute and opts.compare:
            def cmp():
                idx = compat.load_reference(opts.compare)
                return compat.compare(proj, res["api_usage"]["unique"], idx, os.path.abspath(opts.compare))
            res["compatibility"] = guard("compare", cmp)
        if "source_map" in compute:
            counts = {}
            for key in ("hooks", "registrations", "api_usage"):
                c = Counter()
                items = []
                if key == "hooks" and "hooks" in res:
                    items = res["hooks"]["_items"]
                elif key == "registrations" and "registrations" in res:
                    items = [i for g in res["registrations"]["by_kind"].values() for i in g["verified"] + g["unverified"]]
                elif key == "api_usage" and occ:
                    items = occ
                for i in items:
                    c[i["file"]] += 1
                counts[key] = dict(c)
            res["source_map"] = guard("source_map", lambda: structure.build_source_map(proj, counts))
    finally:
        pass
    res["_errors"] += list(src.warnings)
    return res


def write_outputs(res, outdir):
    write = res["_write"]
    written = []
    meta = res["_meta"]
    for name in ALL_FILES:
        if name not in write or res.get(name) is None:
            continue
        data = dict(res[name]) if isinstance(res[name], dict) else {"items": res[name]}
        data.pop("_items", None)
        body = {"meta": meta, **data}
        p = os.path.join(outdir, name + ".json")
        write_json(p, body)
        written.append(p)
    return written


def write_report(res, outdir):
    p = os.path.join(outdir, "API_REPORT.md")
    os.makedirs(outdir, exist_ok=True)
    with open(p, "w", encoding="utf-8") as f:
        f.write(build_report(res))
    return p
