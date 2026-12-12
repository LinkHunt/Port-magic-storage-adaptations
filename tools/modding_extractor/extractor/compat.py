"""Mode --compare: bandingkan API usage mod dengan referensi (folder/file .cs/.dll/teks).
Tidak pernah menyimpulkan 'hilang' hanya karena tidak ada di satu sumber."""
from __future__ import annotations

import os
import json
import re

from .common import HIGH, MEDIUM, LOW, UNKNOWN
from .csharp import parse_file, simple_name
from .dll import analyze_dll_safe
from .loader import open_source, InputError

TEXT_EXT = {".md", ".txt", ".json", ".xml", ".html", ".htm", ".yaml", ".yml", ".csv"}


class RefIndex:
    def __init__(self):
        self.types = {}        # nama sederhana -> [ {full, namespace, members{name:[(min,max)|None]}, bases, source} ]
        self.idents = set()
        self.namespaces = set()
        self.sources = []
        self.extensions = {}

    def add_type(self, full, ns, members, bases, source):
        self.types.setdefault(full.split(".")[-1].split("+")[-1], []).append(
            {"full": full, "namespace": ns, "members": members, "bases": bases, "source": source})
        if ns:
            self.namespaces.add(ns)


def _feed(idx, name, data_fn):
    ext = os.path.splitext(name)[1].lower()
    try:
        if ext == ".cs":
            pf = parse_file(name, data_fn().decode("utf-8", "replace"))
            n = 0
            for t in pf["types"]:
                mem = {}
                for m in t["members"]:
                    if "private" in m["mods"]:
                        continue
                    rng = None
                    if m["kind"] in ("method", "constructor", "delegate"):
                        ps = m["params"]
                        rng = (sum(1 for p in ps if not p["default"]), len(ps))
                    mem.setdefault(m["name"], []).append(rng)
                idx.add_type(t["full_name"], t["namespace"], mem, [simple_name(b) for b in t["bases"]], name)
                n += 1
            idx.sources.append({"source": name, "kind": "csharp", "types": n})
        elif ext == ".dll":
            d = analyze_dll_safe(data_fn(), name)
            if d.get("error"):
                idx.sources.append({"source": name, "kind": "dll", "error": d["error"]})
                return
            for t in d["public_types"]:
                mem = {}
                for m in t["public_methods"]:
                    pc = m["param_count"]
                    mem.setdefault(m["name"], []).append((pc, pc) if pc is not None else None)
                for p in t["public_properties"]:
                    mem.setdefault(p["name"], []).append(None)
                for f in t["public_fields"]:
                    mem.setdefault(f["name"], []).append(None)
                full = t["name"].replace("+", ".")
                ns = full.rsplit(".", 1)[0] if "." in full else None
                bases = [simple_name(t["base_type"])] if t["base_type"] and not t["base_type"].startswith("UNKNOWN") else []
                idx.add_type(re.sub(r"`\d+", "", full), ns, mem, bases + [simple_name(i) for i in t["interfaces"] if i], name)
            idx.sources.append({"source": name, "kind": "dll", "types": len(d["public_types"]),
                                "assembly": d["assembly"]["name"]})
        elif ext in TEXT_EXT:
            raw = data_fn()
            if ext == ".json":
                try:
                    obj = json.loads(raw.decode("utf-8", "replace"))
                    if _feed_blapi(idx, obj, name):
                        return
                except (ValueError, TypeError):
                    pass

            txt = raw.decode("utf-8", "replace")
            ids = set(re.findall(r"[A-Za-z_]\w*", txt))
            idx.idents |= ids
            idx.sources.append({"source": name, "kind": "text (hanya nama, tanpa struktur)", "identifiers": len(ids)})
    except Exception as ex:
        idx.sources.append({"source": name, "error": "%s: %s" % (type(ex).__name__, ex)})



def _feed_blapi(idx, data, source):
    """Parse BunnyLoader blapi/1 structured API JSON."""
    if not isinstance(data, dict) or data.get("format") != "blapi/1":
        return False

    idx.extensions.update(data.get("ext", {}))
    stats = {"types": 0, "members": 0, "nested": 0}

    def add_type(ns, name, t, parent=None):
        full = ns + "." + name if ns else name
        if parent:
            full = parent + "+" + name

        members = {}
        for item in t.get("members", []):
            if not isinstance(item, list) or len(item) < 4:
                continue

            kind, member_name, flags, return_type = item[:4]
            params = item[4] if len(item) > 4 and isinstance(item[4], list) else []

            if kind == "m":
                required = sum(
                    1 for x in params
                    if isinstance(x, str) and "=" not in x
                )
                maximum = len(params)
                signature = (required, maximum)
            elif kind == "x":
                required = sum(
                    1 for x in params
                    if isinstance(x, str) and "=" not in x
                )
                signature = (required, len(params))
            else:
                signature = None

            members.setdefault(member_name, []).append(signature)
            stats["members"] += 1

        bases = []
        if t.get("extends"):
            bases.append(simple_name(t["extends"]))
        for interface in t.get("implements", []):
            bases.append(simple_name(interface.split("<", 1)[0]))

        idx.add_type(full, ns, members, bases, source)
        stats["types"] += 1

        for nested_name, nested_type in t.get("nested", {}).items():
            stats["nested"] += 1
            add_type(ns, nested_name, nested_type, full)

    def walk(namespaces, prefix=""):
        for name, node in namespaces.items():
            ns = prefix + "." + name if prefix else name
            for type_name, t in node.get("types", {}).items():
                add_type(ns, type_name, t)
            walk(node.get("namespaces", {}), ns)

    walk(data.get("namespaces", {}))

    idx.sources.append({
        "source": source,
        "kind": "blapi/1 structured",
        **stats
    })

    return True


def load_reference(path):
    idx = RefIndex()
    if os.path.isdir(path):
        n = 0
        for dp, dns, fns in os.walk(path):
            dns[:] = [d for d in dns if d not in (".git", "node_modules")]
            for fn in sorted(fns):
                if os.path.splitext(fn)[1].lower() in ({".cs", ".dll"} | TEXT_EXT):
                    n += 1
                    if n > 5000:
                        idx.sources.append({"warning": "referensi dipotong di 5000 file"})
                        return idx
                    full = os.path.join(dp, fn)
                    _feed(idx, os.path.relpath(full, path), lambda p=full: open(p, "rb").read())
    elif os.path.isfile(path):
        try:
            src = open_source(path)
        except InputError:
            src = None
        if src and src.kind in ("zip", "bl", "cs", "dll"):
            for e in src.entries:
                _feed(idx, e.path, e.read)
        else:
            _feed(idx, os.path.basename(path), lambda: open(path, "rb").read())
    else:
        raise InputError("Referensi API tidak ditemukan: %s" % path)
    return idx


def _members_of(idx, tinfo, name, depth=0):
    """Cari member di tipe + base (hanya yang ada di referensi). Return (found, unresolved_bases)."""
    unresolved = []
    if name in tinfo["members"]:
        return tinfo["members"][name], unresolved
    for b in tinfo["bases"]:
        if b in ("Object", "ValueType", "Enum"):
            continue
        cands = idx.types.get(b)
        if not cands:
            unresolved.append(b)
            continue
        if depth < 8:
            f, u = _members_of(idx, cands[0], name, depth + 1)
            if f:
                return f, unresolved
            unresolved += u
    return None, unresolved



def _extension_method_candidates(idx, method):
    """Cari method pada extension provider dari metadata blapi/1."""
    providers = set()
    for values in idx.extensions.values():
        if isinstance(values, str):
            values = [values]
        if isinstance(values, list):
            providers.update(x for x in values if isinstance(x, str))

    found = []
    for full in sorted(providers):
        simple = full.rsplit(".", 1)[-1]
        for t in idx.types.get(simple, []):
            if t["full"] != full:
                continue
            for sig in t["members"].get(method, []):
                if sig is None:
                    continue
                lo, hi = sig
                # Parameter pertama adalah receiver extension method.
                found.append((full, max(0, lo - 1), max(0, hi - 1)))
    return found


def compare(project, unique_api, idx, ref_path):
    results, counts = [], {"MATCH": 0, "MISSING": 0, "UNKNOWN": 0, "POSSIBLE MISMATCH": 0}
    excluded = 0
    local = project.local_type_names
    for u in unique_api:
        kind = u["kind"]
        if kind in ("extension_method_definition", "local_method_call", "unqualified_call") :
            excluded += 1
            continue
        if kind == "inheritance" and simple_name(u["api"]) in local:
            excluded += 1
            continue
        name = re.sub(r"<.*", "", u["api"])
        segs = name.split(".")
        status, reason, conf, matches = UNKNOWN, "", LOW, []

        if kind == "extension_method_call_candidate":
            method = segs[-1]
            candidates = _extension_method_candidates(idx, method)
            arg_counts = u.get("arg_counts") or []
            valid = [
                x for x in candidates
                if not arg_counts or any(x[1] <= a <= x[2] for a in arg_counts)
            ]
            if valid:
                matches = sorted(set(x[0] for x in valid))
                reason = (
                    "extension method ditemukan pada provider %s; "
                    "tipe receiver belum terverifikasi"
                    % ", ".join(matches[:5])
                )
                conf = MEDIUM
            else:
                reason = (
                    "belum ditemukan definisi extension method '%s' "
                    "dengan jumlah argumen yang sesuai"
                    % method
                )
                conf = LOW

            counts[UNKNOWN] += 1
            results.append({
                "api": u["api"],
                "usage_kind": kind,
                "status": UNKNOWN,
                "confidence": conf,
                "reason": reason,
                "reference_candidates": matches,
                "usage_count": u["count"],
                "evidence": u["first_occurrences"]
            })
            continue

        # Prefer a receiver type inferred from an actual source declaration.
        # This is stronger than guessing the owner from the last member name.
        resolved_types = u.get("resolved_receiver_types") or []
        if kind in ("invocation", "member_access") and resolved_types and len(segs) > 1:
            resolved_infos = []
            for resolved_type in resolved_types:
                resolved_simple = simple_name(resolved_type)
                for tinfo in idx.types.get(resolved_simple, []):
                    resolved_infos.append((resolved_type, tinfo))
            if resolved_infos:
                member = segs[-1]
                resolved_found = None
                resolved_owner = None
                for resolved_type, tinfo in resolved_infos:
                    found, _ = _members_of(idx, tinfo, member)
                    if found:
                        resolved_found, resolved_owner = found, tinfo["full"]
                        break
                if resolved_found:
                    status, reason, conf = "MATCH", (
                        "receiver ter-resolve sebagai %s; member '%s' ditemukan"
                        % (resolved_owner, member)
                    ), MEDIUM
                    matches = [resolved_owner]
                else:
                    status, reason, conf = "POSSIBLE MISMATCH", (
                        "receiver ter-resolve (%s), tetapi member '%s' tidak ditemukan pada tipe/base referensi"
                        % (", ".join(sorted(set(x[0] for x in resolved_infos))), member)
                    ), MEDIUM
                    matches = sorted(set(x[1]["full"] for x in resolved_infos))[:3]
                counts[status] += 1
                results.append({"api": u["api"], "usage_kind": kind, "status": status,
                                "confidence": conf, "reason": reason,
                                "reference_candidates": matches, "usage_count": u["count"],
                                "evidence": u["first_occurrences"]})
                continue

        ti = next((i for i, s in enumerate(segs) if s in idx.types), None)
        if segs[0] in local:
            excluded += 1
            continue
        if segs[0] == "System":
            reason = "kemungkinan BCL .NET (bukan bagian API BunnyLoader)"
        elif ti is None:
            last = segs[-1]
            cands = [t["full"] for ts in idx.types.values() for t in ts if last in t["members"]][:5]
            if kind in ("type_reference", "constructor_call", "inheritance") and len(segs) == 1:
                if name in idx.idents:
                    status, reason, conf = "MATCH", "nama ditemukan di referensi teks (tanpa struktur)", LOW
                else:
                    reason = "tipe tidak ada di referensi yang diberikan; belum cukup untuk menyimpulkan MISSING"
            elif cands:
                reason = "receiver tidak diketahui; member '%s' ada di tipe referensi lain: %s" % (last, ", ".join(cands))
                matches = cands
            elif last in idx.idents:
                status, reason, conf = "MATCH", "nama member ditemukan di referensi teks (tanpa struktur)", LOW
            elif len(segs) > 2 and ".".join(segs[:-1]) in idx.namespaces and kind != "member_access":
                status, reason, conf = "MISSING", "namespace %s ada di referensi tetapi tipe '%s' tidak" % (".".join(segs[:-1]), last), MEDIUM
            else:
                reason = "tidak ditemukan di referensi; tidak cukup bukti untuk menyatakan MISSING"
        else:
            tname = segs[ti]
            tinfos = idx.types[tname]
            if ti + 1 >= len(segs):
                status, reason, conf = "MATCH", "tipe '%s' ditemukan di referensi" % tname, MEDIUM
                matches = [t["full"] for t in tinfos][:3]
            else:
                member = segs[ti + 1]
                found, unres = None, []
                for tinfo in tinfos:
                    found, un = _members_of(idx, tinfo, member)
                    unres += un
                    if found:
                        matches = [tinfo["full"]]
                        break
                if found:
                    ac = u.get("arg_counts") or []
                    ranges = [r for r in found if r]
                    if ac and ranges and ti + 2 == len(segs) and all(not any(lo <= a <= hi for lo, hi in ranges) for a in ac):
                        status, reason, conf = "POSSIBLE MISMATCH", "jumlah argumen %s tidak cocok dengan overload di referensi %s" % (ac, sorted(set(ranges))), MEDIUM
                    else:
                        status, reason, conf = "MATCH", "tipe dan member ditemukan di referensi" + (
                            " (segmen setelah member pertama tidak diperiksa)" if ti + 2 < len(segs) else ""), MEDIUM
                else:
                    if unres:
                        reason = "member tidak ada di '%s', tetapi base type %s tidak ada di referensi - tidak bisa disimpulkan" % (tname, sorted(set(unres)))
                    else:
                        status, reason, conf = "POSSIBLE MISMATCH", "tipe '%s' ada di referensi tetapi member '%s' tidak ditemukan di tipe/base-nya" % (tname, member), MEDIUM
                    matches = [t["full"] for t in tinfos][:3]
        counts[status] += 1
        results.append({"api": u["api"], "usage_kind": kind, "status": status, "confidence": conf, "reason": reason,
                        "reference_candidates": matches, "usage_count": u["count"],
                        "evidence": u["first_occurrences"]})
    return {"note": "MATCH/MISSING/UNKNOWN/POSSIBLE MISMATCH hanyalah perbandingan nama terhadap sumber di bawah. "
                    "Absen di satu sumber != tidak ada di BunnyLoader.",
            "reference_path": ref_path, "reference_sources": idx.sources,
            "reference_stats": {"types": sum(len(v) for v in idx.types.values()), "text_identifiers": len(idx.idents)},
            "summary": {"compared": len(results), "excluded_local_or_definitions": excluded, **counts},
            "results": sorted(results, key=lambda r: (["POSSIBLE MISMATCH", "MISSING", "UNKNOWN", "MATCH"].index(r["status"]), -r["usage_count"]))}
