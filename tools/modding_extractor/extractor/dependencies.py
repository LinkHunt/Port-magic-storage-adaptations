"""Analisis dependency: manifest, build.txt/.csproj, namespace eksternal, referensi assembly DLL."""
from __future__ import annotations

import re

from .common import HIGH, MEDIUM, LOW, NOT_AVAILABLE, ev
from .knowledge import PLATFORM_ASM_PREFIXES, PLATFORM_NS_PREFIXES


def _is_platform(name, prefixes):
    return any(name == p or name.startswith(p + ".") or (p in ("mscorlib", "netstandard") and name.startswith(p))
               for p in prefixes)


def analyze_dependencies(source, project, manifest, dlls):
    out = {"note": "Dependency dilaporkan apa adanya dari file; klasifikasi 'platform' vs 'pihak ketiga' hanya dugaan "
                   "berbasis nama (daftar nama BunnyLoader tidak diketahui tool ini).",
           "manifest_dependencies": [], "build_file_references": [], "project_file_references": [],
           "assembly_references": [], "external_namespaces": [], "third_party_libraries": [], "errors": []}
    for m in manifest.get("manifests", []):
        if m.get("parse_ok"):
            for d in m["dependencies"]:
                out["manifest_dependencies"].append({"manifest": m["path"], "source_key": d["source_key"],
                                                     "line": d["line"], "entries": d["entries"], "confidence": HIGH})
    for e in source.entries:
        low = e.path.lower()
        try:
            if low.rsplit("/", 1)[-1] == "build.txt":
                for n, ln in enumerate(e.text().splitlines(), 1):
                    mt = re.match(r"\s*(\w*(?:[Rr]eference|[Dd]epend)\w*)\s*=\s*(.*)$", ln)
                    if mt:
                        out["build_file_references"].append(
                            ev(e.path, n, "build_reference", ln, HIGH, key=mt.group(1),
                               values=[x.strip() for x in re.split(r"[,;]", mt.group(2)) if x.strip()]))
            elif low.endswith((".csproj", ".props", ".targets")):
                text = e.text()
                if re.search(r"<!(DOCTYPE|ENTITY)", text, re.I):
                    out["errors"].append("%s: DOCTYPE/ENTITY ditolak (keamanan XML)" % e.path)
                    continue
                for n, ln in enumerate(text.splitlines(), 1):
                    for kind in ("Reference", "PackageReference", "ProjectReference"):
                        mt = re.search(r"<%s\s+[^>]*?(?:Include|Update)\s*=\s*\"([^\"]+)\"(?:[^>]*?Version\s*=\s*\"([^\"]+)\")?" % kind, ln)
                        if mt:
                            out["project_file_references"].append(
                                ev(e.path, n, kind, ln, HIGH, name=mt.group(1), version=mt.group(2) or NOT_AVAILABLE))
        except Exception as ex:
            out["errors"].append("%s: %s" % (e.path, ex))
    for d in dlls:
        for r in d.get("referenced_assemblies", []):
            plat = _is_platform(r["name"], PLATFORM_ASM_PREFIXES)
            out["assembly_references"].append({"from_dll": d["file"], "name": r["name"], "version": r["version"],
                                               "category_guess": "platform/BCL" if plat else "pihak-ketiga/lainnya",
                                               "confidence": MEDIUM})
            if not plat:
                out["third_party_libraries"].append({"name": r["name"], "version": r["version"], "via": d["file"]})
    own = {n for n in project.local_namespaces}
    seen = {}
    for pf in project.files:
        for u in pf["usings"]:
            ns = u["namespace"]
            if u["alias"] or "<" in ns:
                continue
            if _is_platform(ns, PLATFORM_NS_PREFIXES) or any(ns == o or ns.startswith(o + ".") or o.startswith(ns + ".") for o in own):
                continue
            seen.setdefault(ns, []).append("%s:%d" % (pf["path"], u["line"]))
    for ns, locs in sorted(seen.items()):
        match = [r["name"] for r in out["assembly_references"] if ns == r["name"] or ns.startswith(r["name"] + ".")]
        out["external_namespaces"].append({"namespace": ns, "used_in": locs[:10], "confidence": MEDIUM,
                                           "matching_assembly_refs": match,
                                           "note": "bukan namespace mod sendiri & bukan prefix platform yang dikenal; asal pasti UNKNOWN"})
    return out
