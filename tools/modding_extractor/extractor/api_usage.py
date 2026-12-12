"""Ekstraksi penggunaan API (BUKAN definisi API). Signature tidak pernah ditebak: external -> UNKNOWN."""
from __future__ import annotations

import re

from .common import HIGH, MEDIUM, LOW, UNKNOWN, ev
from .csharp import locate, count_args, simple_name
from .knowledge import KEYWORDS, LINQ_NAMES
from .source_types import SourceTypeResolver

CHAIN_RE = re.compile(r"(?<![\w.@$])([A-Za-z_]\w*(?:[ \t]*\??\.[ \t]*[A-Za-z_]\w*)*)")
NEW_RE = re.compile(r"\bnew\s+([A-Za-z_][\w.]*)\s*(<[^<>(){};]*(?:<[^<>]*>[^<>(){};]*)*>)?\s*([(\[{])")
TYPEOF_RE = re.compile(r"\b(?:typeof|default)\s*\(\s*([A-Za-z_][\w.]*)")
ISAS_RE = re.compile(r"\b(?:is|as)\s+(?:not\s+)?([A-Z][\w.]*)")
DECL_RE = re.compile(r"(?<![\w.])([A-Z]\w*)(?:<[^<>;(){}]*>)?\s+[a-z_]\w*\s*(?==|;|,|\)|\bin\b)")
DECL_AFTER = re.compile(r"\s*(?:<[^<>()]*(?:<[^<>]*>[^<>()]*)*>)?\s+[A-Za-z_]\w*\s*(?:=(?!=)|;|,|\)|\bin\b)")
GENERIC_CALL = re.compile(r"\s*<([^<>()\[\];=&|]*(?:<[^<>]*>[^<>()\[\];=&|]*)*)>\s*(?=\()")
PRE_OK = {"return", "await", "yield", "throw", "case", "in", "else", "do", "out", "ref", "when", "and", "or",
          "not", "if", "while", "foreach", "for", "switch", "lock", "using"}
PRE_SKIP = {"new", "class", "struct", "interface", "enum", "namespace", "record", "is", "as", "typeof",
            "delegate", "event"}


def _prep(pf):
    """Salinan masked tanpa baris using & header namespace agar tidak terhitung sebagai API usage."""
    s = pf["_masked"]
    out = list(s)
    for mt in re.finditer(r"^[ \t]*(?:global[ \t]+)?using\b[^;(]*;|\bnamespace\s+[\w.]+", s, re.M):
        for k in range(mt.start(), mt.end()):
            if out[k] not in "\r\n":
                out[k] = " "
    return "".join(out)


def extract_api_usage(project, max_occ=60000):
    resolver = SourceTypeResolver(project)
    occ = []
    truncated = False

    def add(pf, pos, kind, name, conf, **extra):
        nonlocal truncated
        if len(occ) >= max_occ:
            truncated = True
            return
        line = pf["_li"].line(pos)
        owner, member = locate(pf, pos)
        segs = name.split(".")
        d = ev(pf["path"], line, kind, pf["_li"].line_text(line), conf, api=name, owner=owner, in_member=member,
               signature=UNKNOWN, is_definition=False)
        d.update(extra)
        if kind in ("invocation", "member_access", "extension_method_call_candidate"):
            resolved = resolver.resolve(pf, pos, name, kind)
            if resolved:
                d["resolved_receiver_type"] = resolved["type"]
                d["resolved_receiver_simple_type"] = resolved["simple_type"]
                d["receiver_type_confidence"] = resolved["confidence"]
                d["receiver_type_source"] = resolved["source"]
        occ.append(d)

    for pf in project.files:
        c = _prep(pf)
        for mt in NEW_RE.finditer(c):
            br = mt.group(3)
            add(pf, mt.start(1), "constructor_call", mt.group(1), MEDIUM, receiver_kind="type",
                array_creation=br == "[", object_initializer=br == "{",
                type_args=(mt.group(2) or "")[1:-1] or None,
                arg_count=count_args(c, mt.end() - 1) if br == "(" else None)
        for mt in TYPEOF_RE.finditer(c):
            add(pf, mt.start(1), "type_reference", mt.group(1), MEDIUM, receiver_kind="type", via="typeof/default")
        for mt in ISAS_RE.finditer(c):
            add(pf, mt.start(1), "type_reference", mt.group(1), MEDIUM, receiver_kind="type", via="is/as")
        for mt in DECL_RE.finditer(c):
            nm = re.sub(r"<.*", "", mt.group(1))
            if nm.split(".")[0] in KEYWORDS:
                continue
            add(pf, mt.start(1), "type_reference", nm, LOW, receiver_kind="type", via="deklarasi variabel/parameter")
        for mt in CHAIN_RE.finditer(c):
            chain = re.sub(r"\s+", "", mt.group(1)).replace("?.", ".")
            segs = chain.split(".")
            if segs[0] in KEYWORDS and segs[0] not in ("this", "base"):
                continue
            pm = re.search(r"(\w+)\s*$", c[max(0, mt.start() - 24): mt.start()])
            if pm and pm.group(1) in PRE_SKIP:
                continue
            prev = c[:mt.start()].rstrip()[-1:]
            if prev == "[":
                continue  # atribut, bukan pemanggilan
            decl_like = bool((pm and pm.group(1) not in PRE_OK) or prev in ">]")
            rest = c[mt.end(): mt.end() + 300]
            targs, is_call, open_pos = None, False, None
            g = GENERIC_CALL.match(rest)
            if g:
                targs, is_call = g.group(1).strip(), True
                open_pos = mt.end() + g.end()
            elif rest.lstrip().startswith("("):
                is_call = True
                open_pos = mt.end() + len(rest) - len(rest.lstrip())
            wr = bool(re.match(r"\s*(=(?!=)|\+=|-=|\*=|/=|\+\+|--)", rest))
            root = segs[0]
            rk = root if root in ("this", "base") else ("type_or_member" if root[0].isupper() else "instance_or_local")
            last = segs[-1]
            if not is_call and len(segs) > 1 and DECL_AFTER.match(rest) and not re.match(r"\s+(is|as|in)\b", rest):
                add(pf, mt.start(), "type_reference", chain, LOW, receiver_kind="type", via="deklarasi variabel/parameter")
                continue
            if decl_like and not is_call:
                if len(segs) > 1:
                    add(pf, mt.start(), "type_reference", chain, LOW, receiver_kind="type", via="deklarasi (nama berkualifikasi)")
                continue
            if decl_like and is_call:
                continue  # deklarasi method/konstruktor, bukan pemanggilan
            if is_call:
                local = last in project.local_methods and len(segs) == 1
                if len(segs) == 1:
                    kind, conf = ("local_method_call", MEDIUM) if local else ("unqualified_call", LOW)
                elif last in project.ext_methods:
                    kind, conf = "extension_method_call_candidate", MEDIUM
                elif last in LINQ_NAMES and rk == "instance_or_local":
                    kind, conf = "extension_method_call_candidate", LOW
                else:
                    kind, conf = "invocation", (MEDIUM if rk != "instance_or_local" else LOW)
                extra = {"receiver_kind": rk, "arg_count": count_args(c, open_pos), "type_args": targs}
                if kind == "extension_method_call_candidate":
                    extra["extension_source"] = ("mod-defined (by name)" if last in project.ext_methods
                                                 else "kemungkinan System.Linq (by name)")
                if last in project.local_methods:
                    extra["local_name_matches"] = [{"owner": m["owner"], "declared_signature": _sig(m), "line": m["line"]}
                                                   for m in project.local_methods[last][:3]]
                add(pf, mt.start(), kind, chain, conf, **extra)
            elif len(segs) > 1:
                add(pf, mt.start(), "member_access", chain, MEDIUM if rk == "type_or_member" else LOW,
                    receiver_kind=rk, access="write" if wr else "read",
                    note="property atau field tidak dapat dibedakan dari sintaks")
    for t in project.types:
        for b in t["bases"]:
            nm = simple_name(b)
            occ.append(ev(t["file"], t["line"], "inheritance", "%s : %s" % (t["name"], b), HIGH, api=b, owner=t["full_name"],
                          in_member=None, signature=UNKNOWN, is_definition=False, receiver_kind="type",
                          defined_in_mod=nm in project.local_type_names))
        for m in t["members"]:
            if m["kind"] == "method" and t["is_static"] and m["params"] and m["params"][0].get("this"):
                occ.append(ev(t["file"], m["line"], "extension_method_definition", _sig(m), HIGH, api=m["name"],
                              owner=t["full_name"], in_member=m["name"], signature=_sig(m) + "  (dari source mod)",
                              is_definition=True, note="Extension method DIDEFINISIKAN oleh mod ini (bukan API BunnyLoader)."))
    return occ, truncated


def _sig(m):
    ps = ", ".join(("%s %s" % (p["type"], p["name"])).strip() for p in m.get("params", []))
    return ("%s %s(%s)" % (m.get("type", ""), m["name"], ps)).strip()


def summarize_api(occ):
    uniq = {}
    for o in occ:
        k = (o["api"], o["category"])
        u = uniq.setdefault(k, {"api": o["api"], "kind": o["category"], "count": 0, "signature": UNKNOWN,
                                "receiver_kind": o.get("receiver_kind"), "arg_counts": set(),
                                "confidence": o["confidence"], "first_occurrences": []})
        u["count"] += 1
        if o.get("arg_count") is not None:
            u["arg_counts"].add(o["arg_count"])
        resolved_type = o.get("resolved_receiver_type")
        if resolved_type:
            u.setdefault("resolved_receiver_types", set()).add(resolved_type)
        if len(u["first_occurrences"]) < 3:
            evidence = {"file": o["file"], "line": o["line"], "snippet": o["snippet"]}
            if resolved_type:
                evidence["resolved_receiver_type"] = resolved_type
            u["first_occurrences"].append(evidence)
    out = []
    for u in sorted(uniq.values(), key=lambda x: (-x["count"], x["api"])):
        u["arg_counts"] = sorted(u["arg_counts"])
        if "resolved_receiver_types" in u:
            u["resolved_receiver_types"] = sorted(u["resolved_receiver_types"])
        out.append(u)
    by_kind = {}
    for o in occ:
        by_kind[o["category"]] = by_kind.get(o["category"], 0) + 1
    return out, by_kind
