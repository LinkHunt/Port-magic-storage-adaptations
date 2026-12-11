"""Util bersama: konstanta, evidence, pembungkus hasil, penulis JSON."""
from __future__ import annotations

import datetime
import json
import os

TOOL_NAME = "Modding API Extractor"
TOOL_VERSION = "1.0.0"

HIGH, MEDIUM, LOW = "HIGH", "MEDIUM", "LOW"
UNKNOWN = "UNKNOWN"
NOT_AVAILABLE = "NOT AVAILABLE"

CONFIDENCE_NOTE = (
    "verified = confidence HIGH (struktur sintaks jelas / metadata langsung). "
    "unverified = MEDIUM/LOW (pola regex/teks, masih dugaan). "
    "'verified' TIDAK berarti API itu terbukti ada di BunnyLoader - "
    "itu urusan mode --compare."
)


def clip(s, n=200):
    s = " ".join(str(s).split())
    return s if len(s) <= n else s[: n - 1] + "…"


def ev(file, line, _kind, snippet, confidence, **extra):
    """Satu temuan beserta buktinya (file, baris, kategori, potongan kode, confidence).
    'kind' = jenis temuan; 'category' = kelompok (default sama dengan kind, bisa ditimpa)."""
    d = {"file": file, "line": line, "kind": _kind, "category": extra.pop("category", _kind),
         "snippet": clip(snippet), "confidence": confidence}
    d.update(extra)
    return d


def split_conf(items):
    ver = [i for i in items if i.get("confidence") == HIGH]
    unv = [i for i in items if i.get("confidence") != HIGH]
    return ver, unv


def wrap(items, **extra):
    ver, unv = split_conf(items)
    out = {"note": CONFIDENCE_NOTE,
           "summary": {"total": len(items), "verified": len(ver), "unverified": len(unv)}}
    out.update(extra)
    out["verified"] = ver
    out["unverified"] = unv
    return out


def grouped(items, keyfn, group_name="by_group", **extra):
    groups = {}
    for it in items:
        groups.setdefault(keyfn(it), []).append(it)
    by = {}
    for k in sorted(groups, key=str):
        ver, unv = split_conf(groups[k])
        by[k] = {"count": len(groups[k]), "verified": ver, "unverified": unv}
    nver = sum(len(v["verified"]) for v in by.values())
    out = {"note": CONFIDENCE_NOTE,
           "summary": {"total": len(items), "verified": nver, "unverified": len(items) - nver,
                       "groups": {k: v["count"] for k, v in by.items()}}}
    out.update(extra)
    out[group_name] = by
    return out


def now_iso():
    return datetime.datetime.now(datetime.timezone.utc).isoformat(timespec="seconds")


def write_json(path, obj):
    os.makedirs(os.path.dirname(os.path.abspath(path)), exist_ok=True)
    with open(path, "w", encoding="utf-8") as f:
        json.dump(obj, f, ensure_ascii=False, indent=2, default=str)
        f.write("\n")


def decode_text(data: bytes) -> str:
    if data[:2] in (b"\xff\xfe", b"\xfe\xff"):
        return data.decode("utf-16", errors="replace")
    try:
        return data.decode("utf-8-sig")
    except UnicodeDecodeError:
        return data.decode("latin-1")
