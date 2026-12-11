"""Pemindai C# ringan tanpa dependency (masking + scan struktur).

BUKAN parser C# penuh: tidak membangun AST. Komentar/string di-mask lalu deklarasi
(namespace, using, tipe, member) dipindai dengan regex + penghitung kurung. Hasil dari
deklarasi yang terstruktur diberi confidence HIGH; pencarian pola di badan method = MEDIUM/LOW.
Parser berbasis tree-sitter bisa dipasang di modul ini kelak tanpa mengubah modul lain.
"""
from __future__ import annotations

import bisect
import re


class LineIndex:
    def __init__(self, text):
        self.text = text
        self.starts = [0] + [m.end() for m in re.finditer("\n", text)]

    def line(self, pos):
        return bisect.bisect_right(self.starts, pos)

    def line_text(self, n):
        if n < 1 or n > len(self.starts):
            return ""
        s = self.starts[n - 1]
        e = self.text.find("\n", s)
        return self.text[s: len(self.text) if e == -1 else e].rstrip("\r")


def mask(src):
    """Ganti isi komentar, string, char literal, dan baris preprocessor dengan spasi
    (panjang & newline dipertahankan sehingga nomor baris/posisi tetap sama)."""
    out = list(src)
    n = len(src)
    i = 0

    def blank(a, b):
        for k in range(a, min(b, n)):
            if out[k] not in "\r\n":
                out[k] = " "

    while i < n:
        c = src[i]
        nx = src[i + 1] if i + 1 < n else ""
        if c == "/" and nx == "/":
            j = src.find("\n", i)
            j = n if j == -1 else j
            blank(i, j)
            i = j
        elif c == "/" and nx == "*":
            j = src.find("*/", i + 2)
            j = n if j == -1 else j + 2
            blank(i, j)
            i = j
        elif c == "#" and not src[src.rfind("\n", 0, i) + 1:i].strip():
            j = src.find("\n", i)
            j = n if j == -1 else j
            blank(i, j)
            i = j
        elif c == '"':
            if src.startswith('"""', i):
                q = len(re.match(r'"+', src[i:]).group(0))
                j = src.find('"' * q, i + q)
                j = n if j == -1 else j + q
                blank(i + q, j - q)
                i = j
                continue
            verbatim = (i > 0 and src[i - 1] == "@") or (i > 1 and src[i - 2:i] in ("@$", "$@"))
            j = i + 1
            if verbatim:
                while j < n:
                    if src[j] == '"':
                        if src[j + 1:j + 2] == '"':
                            j += 2
                            continue
                        break
                    j += 1
            else:
                while j < n:
                    if src[j] == "\\":
                        j += 2
                        continue
                    if src[j] in '"\n':
                        break
                    j += 1
            blank(i + 1, j)
            i = j + 1
        elif c == "'":
            j = i + 1
            while j < n:
                if src[j] == "\\":
                    j += 2
                    continue
                if src[j] in "'\n":
                    break
                j += 1
            blank(i + 1, j)
            i = j + 1
        else:
            i += 1
    return "".join(out)


def build_braces(m):
    st, mp = [], {}
    for mt in re.finditer(r"[{}]", m):
        if mt.group() == "{":
            st.append(mt.start())
        elif st:
            mp[st.pop()] = mt.start()
    return mp


def split_top(s, sep=","):
    out, depth, cur, prev = [], 0, [], ""
    for c in s:
        if c in "<([{":
            depth += 1
        elif c in ">)]}" and not (c == ">" and prev == "="):
            depth = max(0, depth - 1)
        if c == sep and depth == 0:
            out.append("".join(cur))
            cur = []
        else:
            cur.append(c)
        prev = c
    out.append("".join(cur))
    return out


def simple_name(t):
    t = re.sub(r"<.*>\s*$", "", t.strip())
    t = re.sub(r"\(.*\)\s*$", "", t)
    return t.split(".")[-1].strip()


def strip_attrs(h):
    """Buang blok [Attr] di awal. Return (sisa, offset_terbuang, [nama atribut])."""
    off, attrs, s = 0, [], h
    while True:
        ls = s.lstrip()
        skipped = len(s) - len(ls)
        if not ls.startswith("["):
            break
        depth, end = 0, -1
        for i, c in enumerate(ls):
            if c == "[":
                depth += 1
            elif c == "]":
                depth -= 1
                if depth == 0:
                    end = i
                    break
        if end == -1:
            break
        for part in split_top(ls[1:end]):
            mm = re.match(r"\s*(?:\w+\s*:\s*)?([A-Za-z_][\w.]*)", part)
            if mm:
                attrs.append(mm.group(1))
        off += skipped + end + 1
        s = ls[end + 1:]
    return s, off, attrs


TYPE_RE = re.compile(r"""
 (?P<mods>(?:\b(?:public|internal|private|protected|static|abstract|sealed|partial|unsafe|readonly|ref|new|file)\s+)*)
 \b(?P<kind>class|struct|interface|enum|record(?:\s+(?:class|struct))?)\s+
 (?P<name>[A-Za-z_]\w*)\s*
 (?P<gen><[^<>{};()]*(?:<[^<>]*>[^<>{};()]*)*>)?\s*
 (?P<prim>\((?:[^()]|\([^()]*\))*\))?\s*
 (?::\s*(?P<bases>[^{;]*?))?\s*
 (?P<end>\{|;)
""", re.X | re.S)
NS_RE = re.compile(r"\bnamespace\s+([A-Za-z_][\w.]*)\s*([{;])")
USING_RE = re.compile(
    r"^[ \t]*(?:(global)[ \t]+)?using[ \t]+(?:(static)[ \t]+)?(?:([A-Za-z_]\w*)[ \t]*=[ \t]*)?"
    r"([A-Za-z_][\w.<>,\[\]?]*(?:[ \t]*,[ \t]*[\w.<>\[\]?]+)*)[ \t]*;", re.M)

MODS = {"public", "private", "protected", "internal", "static", "abstract", "virtual", "override",
        "sealed", "new", "readonly", "unsafe", "extern", "partial", "async", "const", "volatile",
        "required", "ref", "fixed", "implicit", "explicit"}
_TYPE_START = re.compile(
    r"^(?:(?:public|private|protected|internal|static|abstract|sealed|partial|unsafe|readonly|ref|new|file)\s+)*"
    r"(?:class|struct|interface|enum|record)\b")
_DELEGATE = re.compile(
    r"^(?:(?:public|private|protected|internal|static|unsafe|new)\s+)*delegate\s+(?P<ret>.+?)\s+"
    r"(?P<name>[A-Za-z_]\w*)\s*(?:<[^()]*>)?\s*\((?P<p>.*)\)\s*(?:where.*)?$", re.S)
_EVENT = re.compile(r"^(?P<m>(?:\w+\s+)*?)event\s+(?P<type>.+?)\s+(?P<name>[A-Za-z_][\w.]*)\s*$", re.S)
_ASSIGN = re.compile(r"(?<![=!<>])=(?!=)")


def _is_initializer(h):
    t = h
    while True:
        t2 = re.sub(r"\([^()]*\)", "", t)
        if t2 == t:
            break
        t = t2
    return bool(_ASSIGN.search(t))


def iter_members(m, braces, start, end):
    """Hasilkan (hdr_start, hdr_end, terminator, body_start, body_end) untuk tiap member level-atas."""
    i, seg, par = start, start, 0
    while i < end:
        c = m[i]
        if c in "([":
            par += 1
        elif c in ")]":
            par = par - 1 if par > 0 else 0
        elif par == 0 and c == ";":
            yield seg, i, ";", None, None
            seg = i + 1
        elif par == 0 and c == "{":
            close = braces.get(i)
            if close is None or close > end:
                close = end
            if _is_initializer(m[seg:i]):
                i = close + 1
                continue
            yield seg, i, "{", i, close
            i = close + 1
            seg = i
            continue
        i += 1


def parse_params(ptxt):
    params = []
    if not ptxt.strip():
        return params
    for part in split_top(ptxt):
        part, _, _ = strip_attrs(part)
        has_default = bool(_ASSIGN.search(re.sub(r"\([^()]*\)", "", part)))
        part = _ASSIGN.split(part, 1)[0].strip()
        is_this = bool(re.match(r"this\s", part))
        toks = [t for t in re.split(r"\s+(?![^<>]*>)", part) if t]
        toks = [t for t in toks if t not in ("this", "ref", "out", "in", "params", "scoped", "readonly")]
        if not toks:
            continue
        params.append({"type": " ".join(toks[:-1]) or "UNKNOWN", "name": toks[-1],
                       "default": has_default, "this": is_this})
    return params


def parse_member(raw, term):
    clean, off, attrs = strip_attrs(raw)
    h = clean.strip()
    if not h or h.startswith("="):
        return None
    lead = off + (len(clean) - len(clean.lstrip()))
    if _TYPE_START.match(h):
        return {"kind": "type"}
    base = {"attrs": attrs, "lead": lead, "mods": [], "type": "", "params": [], "tail": ""}
    md = _DELEGATE.match(h)
    if md:
        mods = [w for w in h.split("delegate")[0].split() if w in MODS]
        base.update(kind="delegate", name=md.group("name"), mods=mods, type=md.group("ret"),
                    params=parse_params(md.group("p")))
        return base
    me = _EVENT.match(h)
    if me:
        base.update(kind="event", name=me.group("name"), type=me.group("type"),
                    mods=[w for w in me.group("m").split() if w in MODS])
        return base
    p = h.find("(")
    eq = _ASSIGN.search(h)
    if "operator" in h.split("(")[0].split():
        pre = h[:p] if p != -1 else h
        before, _, opname = pre.partition("operator")
        base.update(kind="operator", name="operator " + opname.strip(),
                    mods=[w for w in before.split() if w in MODS])
        return base
    if p != -1 and (eq is None or p < eq.start()):
        prefix = h[:p].strip()
        q, depth = -1, 0
        for k in range(p, len(h)):
            if h[k] == "(":
                depth += 1
            elif h[k] == ")":
                depth -= 1
                if depth == 0:
                    q = k
                    break
        ptxt = h[p + 1: q if q != -1 else len(h)]
        tail = h[q + 1:] if q != -1 else ""
        nm = re.search(r"([A-Za-z_]\w*(?:\s*\.\s*[A-Za-z_]\w*)*)\s*(?:<[^()]*>)?\s*$", prefix)
        if not nm:
            return None
        name = re.sub(r"\s+", "", nm.group(1))
        rest = prefix[: nm.start()].strip()
        mods = []
        while True:
            mm = re.match(r"(\w+)\s+", rest + " ")
            if mm and mm.group(1) in MODS:
                mods.append(mm.group(1))
                rest = rest[mm.end():].lstrip()
            else:
                break
        kind = "method"
        if rest == "~":
            kind, rest = "destructor", ""
        elif rest == "":
            kind = "constructor"
        base.update(kind=kind, name=name, mods=mods, type=rest, params=parse_params(ptxt), tail=tail.strip(),
                    expression_bodied="=>" in tail)
        return base
    # field / property / indexer
    if re.search(r"\bthis\s*\[", h):
        base.update(kind="indexer", name="this[]")
        return base
    prefix = h[: eq.start()] if eq else h
    kind = "field"
    if eq and h[eq.start():].startswith("=>") and term == ";":
        kind = "property"
    elif not eq and term == "{":
        kind = "property"
    nm = re.search(r"([A-Za-z_]\w*)\s*(?:,.*)?$", prefix.strip(), re.S)
    if not nm:
        return None
    rest = prefix.strip()[: nm.start()].strip()
    mods = []
    while True:
        mm = re.match(r"(\w+)\s+", rest + " ")
        if mm and mm.group(1) in MODS:
            mods.append(mm.group(1))
            rest = rest[mm.end():].lstrip()
        else:
            break
    if not rest:  # bukan deklarasi member yang valid
        return None
    base.update(kind=kind, name=nm.group(1), mods=mods, type=rest)
    return base


def _enum_members(m, bs, be, li):
    out = []
    pos = bs + 1
    for part in split_top(m[bs + 1: be]):
        s, off, _ = strip_attrs(part)
        mm = re.match(r"\s*([A-Za-z_]\w*)", s)
        if mm:
            out.append({"kind": "enum_member", "name": mm.group(1), "mods": [], "type": "", "params": [],
                        "line": li.line(pos + off + mm.start(1)), "attrs": []})
        pos += len(part) + 1
    return out


def parse_file(path, text):
    m = mask(text)
    li = LineIndex(text)
    braces = build_braces(m)
    usings = []
    first_type = TYPE_RE.search(m)
    limit = first_type.start() if first_type else len(m)
    for mt in USING_RE.finditer(m):
        if mt.start() > limit and mt.group(3) is None:
            pass
        usings.append({"namespace": re.sub(r"\s+", "", mt.group(4)), "alias": mt.group(3),
                       "static": bool(mt.group(2)), "global": bool(mt.group(1)),
                       "line": li.line(mt.start(4))})
    ns_spans = []
    for mt in NS_RE.finditer(m):
        if mt.group(2) == "{":
            bs = mt.end() - 1
            ns_spans.append((bs, braces.get(bs, len(m)), mt.group(1), li.line(mt.start())))
        else:
            ns_spans.append((mt.end(), len(m), mt.group(1), li.line(mt.start())))
    types = []
    for mt in TYPE_RE.finditer(m):
        s = mt.start()
        kw = mt.group("kind").split()[0]
        bs = mt.end() - 1 if mt.group("end") == "{" else None
        be = braces.get(bs, len(m)) if bs is not None else None
        prev = max(m.rfind(";", 0, s), m.rfind("}", 0, s), m.rfind("{", 0, s))
        _, _, tattrs = strip_attrs(m[prev + 1: s])
        bases = []
        if mt.group("bases"):
            braw = re.split(r"\bwhere\b", mt.group("bases"))[0]
            bases = [re.sub(r"\s+", " ", re.sub(r"\(.*\)\s*$", "", b, flags=re.S)).strip()
                     for b in split_top(braw) if b.strip()]
        gen = []
        if mt.group("gen"):
            gen = [re.sub(r"^(in|out)\s+", "", g.strip()) for g in split_top(mt.group("gen")[1:-1])]
        mods = mt.group("mods").split()
        nsn = [n for n in sorted((x for x in ns_spans if x[0] <= s < x[1]), key=lambda x: x[0])]
        t = {"name": mt.group("name"), "kind": kw, "modifiers": mods, "generic_params": gen,
             "bases": bases, "attrs": tattrs, "file": path,
             "namespace": ".".join(n[2] for n in nsn) or None,
             "line": li.line(s), "end_line": li.line(be) if be is not None else li.line(mt.end()),
             "is_abstract": "abstract" in mods, "is_static": "static" in mods,
             "is_sealed": "sealed" in mods, "is_partial": "partial" in mods,
             "is_record": mt.group("kind").startswith("record"),
             "_body": (bs, be) if bs is not None else None, "members": [], "parent": None}
        types.append(t)
    for t in types:  # induk = tipe terkecil yang melingkupi
        if not t["_body"]:
            continue
        for o in types:
            if o is t or not o["_body"]:
                continue
            if o["_body"][0] < t["_body"][0] < o["_body"][1]:
                if t["parent"] is None or (o["_body"][1] - o["_body"][0]) < t["_pspan"]:
                    t["parent"] = o
                    t["_pspan"] = o["_body"][1] - o["_body"][0]
    for t in types:
        chain, p = [t["name"]], t["parent"]
        while p:
            chain.append(p["name"])
            p = p["parent"]
        t["full_name"] = ".".join(([t["namespace"]] if t["namespace"] else []) + chain[::-1])
        t["parent_name"] = t["parent"]["full_name"] if t["parent"] and "full_name" in t["parent"] else (
            t["parent"]["name"] if t["parent"] else None)
    for t in types:  # full_name induk sudah ada setelah loop di atas
        t["parent_name"] = t["parent"]["full_name"] if t["parent"] else None
        t.pop("_pspan", None)
        t["parent"] = None
    spans = []
    for t in types:
        if not t["_body"] or t["_body"][1] is None:
            continue
        bs, be = t["_body"]
        if t["kind"] == "enum":
            t["members"] = _enum_members(m, bs, be, li)
            continue
        for hs, he, term, mbs, mbe in iter_members(m, braces, bs + 1, be):
            mem = parse_member(m[hs:he], term)
            if not mem or mem["kind"] == "type":
                continue
            mem["line"] = li.line(hs + mem.pop("lead"))
            mem["end_line"] = li.line(mbe if mbe is not None else he)
            mem["_span"] = (hs, mbe if mbe is not None else he)
            mem["owner"] = t["full_name"]
            t["members"].append(mem)
            spans.append((hs, mem["_span"][1], t["full_name"], mem["name"]))
    spans.sort()
    return {"path": path, "lines": len(li.starts), "bytes": len(text.encode("utf-8", "replace")),
            "usings": usings, "namespaces": [{"name": n[2], "line": n[3]} for n in ns_spans],
            "types": types, "_masked": m, "_li": li, "_text": text,
            "_spans": spans, "_span_starts": [s[0] for s in spans]}


def locate(pf, pos):
    """Return (tipe_pemilik, nama_member) untuk posisi karakter."""
    starts, sp = pf["_span_starts"], pf["_spans"]
    i = bisect.bisect_right(starts, pos) - 1
    if i >= 0 and sp[i][0] <= pos <= sp[i][1]:
        return sp[i][2], sp[i][3]
    best = None
    for t in pf["types"]:
        b = t["_body"]
        if b and b[1] is not None and b[0] <= pos <= b[1]:
            if best is None or (b[1] - b[0]) < (best["_body"][1] - best["_body"][0]):
                best = t
    return (best["full_name"] if best else None), None


def count_args(m, open_pos):
    depth, commas, nonempty = 0, 0, False
    for k in range(open_pos, min(len(m), open_pos + 4000)):
        c = m[k]
        if c in "([{":
            depth += 1
        elif c in ")]}":
            depth -= 1
            if depth == 0:
                return commas + 1 if nonempty else 0
        elif c == "," and depth == 1:
            commas += 1
        elif depth >= 1 and not c.isspace():
            nonempty = True
    return None
