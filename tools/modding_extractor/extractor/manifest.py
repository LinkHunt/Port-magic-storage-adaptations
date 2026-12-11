"""Ekstraksi manifest.json tanpa mengasumsikan skema tetap; field tak dikenal ikut disimpan."""
from __future__ import annotations

import json
import re

from .common import HIGH, MEDIUM, NOT_AVAILABLE, clip

ALIASES = {
    "uid": ["uid", "uuid", "guid", "modguid", "moduid"],
    "id": ["id", "modid", "internalname", "identifier", "modidentifier"],
    "name": ["name", "modname", "displayname", "title"],
    "version": ["version", "modversion"],
    "bunnyloader_version": ["bunnyloaderversion", "loaderversion", "bunnyloader", "blversion",
                            "minbunnyloaderversion", "minloaderversion", "requiredloaderversion",
                            "bunnyversion", "apiversion"],
    "terraria_version": ["terrariaversion", "gameversion", "terraria", "minterrariaversion",
                         "targetgameversion", "targetterrariaversion"],
    "author": ["author", "authors", "creator", "developer", "createdby"],
    "description": ["description", "desc", "summary"],
}


def _norm(k):
    return re.sub(r"[^a-z0-9]", "", str(k).lower())


def _flatten(obj, prefix="", depth=0):
    """Hasilkan (path, key, value, depth). Dict di-rekursi sampai kedalaman 3."""
    if isinstance(obj, dict):
        for k, v in obj.items():
            path = "%s.%s" % (prefix, k) if prefix else str(k)
            if isinstance(v, dict) and depth < 3 and v:
                yield from _flatten(v, path, depth + 1)
            else:
                yield path, str(k), v, depth


def _find_line(text, key):
    mt = re.search(r'"%s"\s*:' % re.escape(key), text)
    return text.count("\n", 0, mt.start()) + 1 if mt else None


def _tolerant_loads(text):
    try:
        return json.loads(text), None
    except json.JSONDecodeError as ex:
        first = ex
    t = re.sub(r"(?m)^\s*//.*$", "", text)
    t = re.sub(r",(\s*[}\]])", r"\1", t)
    try:
        return json.loads(t), "JSON tidak standar (komentar/koma akhir) - dibaca dengan mode toleran"
    except json.JSONDecodeError:
        raise first


def _norm_deps(v):
    out = []
    if isinstance(v, str):
        for p in re.split(r"[;,]", v):
            if p.strip():
                out.append({"name": p.strip(), "version": None})
    elif isinstance(v, list):
        for it in v:
            if isinstance(it, str):
                out.append({"name": it, "version": None})
            elif isinstance(it, dict):
                nm = next((it[k] for k in it if _norm(k) in ("name", "id", "uid", "modid", "mod")), None)
                vr = next((it[k] for k in it if "version" in _norm(k)), None)
                out.append({"name": nm if nm is not None else "UNKNOWN", "version": vr, "raw": it})
    elif isinstance(v, dict):
        for k, x in v.items():
            if isinstance(x, (str, int, float)) or x is None:
                out.append({"name": k, "version": x})
            else:
                out.append({"name": k, "version": None, "raw": x})
    return out


def parse_manifests(source):
    found = [e for e in source.entries if e.path.lower().rsplit("/", 1)[-1] == "manifest.json"]
    found.sort(key=lambda e: (e.path.count("/"), e.path))
    if not found:
        return {"status": NOT_AVAILABLE, "found": 0, "primary": None, "manifests": [],
                "note": "manifest.json tidak ditemukan di input."}
    results = []
    for e in found:
        res = {"path": e.path, "parse_ok": False, "error": None}
        try:
            text = e.text()
            data, note = _tolerant_loads(text)
            if note:
                res["parse_note"] = note
            if not isinstance(data, dict):
                raise ValueError("isi manifest bukan JSON object")
        except Exception as ex:
            res["error"] = "%s: %s" % (type(ex).__name__, ex)
            results.append(res)
            continue
        flat = list(_flatten(data))
        consumed, fields = set(), {}
        for canon, aliases in ALIASES.items():
            cands = [f for f in flat if _norm(f[1]) in aliases]
            cands.sort(key=lambda f: (f[3], aliases.index(_norm(f[1]))))
            if cands:
                path, key, val, depth = cands[0]
                consumed.add(path)
                fields[canon] = {"value": val, "source_key": path, "line": _find_line(text, key),
                                 "confidence": HIGH if depth == 0 else MEDIUM}
            else:
                fields[canon] = {"value": NOT_AVAILABLE, "source_key": None, "line": None, "confidence": None}
        deps = []
        for path, key, val, depth in flat:
            n = _norm(key)
            if any(w in n for w in ("depend", "reference", "require")) and path not in consumed:
                consumed.add(path)
                deps.append({"source_key": path, "line": _find_line(text, key), "entries": _norm_deps(val),
                             "confidence": HIGH})
        unknown = [{"key": p, "value": v, "line": _find_line(text, k)}
                   for p, k, v, d in flat if p not in consumed]
        res.update(parse_ok=True, fields=fields, dependencies=deps, unrecognized_fields=unknown, raw=data)
        results.append(res)
    return {"found": len(found), "primary": found[0].path, "manifests": results,
            "note": "Field dikenali lewat alias nama key (tanpa mengasumsikan satu skema); "
                    "field lain disimpan di unrecognized_fields."}
