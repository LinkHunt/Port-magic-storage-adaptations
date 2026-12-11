"""Pembaca metadata .NET (ECMA-335) murni stdlib. Hanya MEMBACA header & tabel metadata:
tidak memuat/menjalankan assembly, dan bukan decompiler (IL tidak disentuh)."""
from __future__ import annotations

import os

from .common import HIGH, NOT_AVAILABLE

MAX_TYPES = 20000
MAX_REFS = 50000


class DllError(Exception):
    pass


CODED = {
    "TypeDefOrRef": (2, [2, 1, 0x1B]),
    "HasConstant": (2, [4, 8, 0x17]),
    "HasCustomAttribute": (5, [6, 4, 1, 2, 8, 9, 0x0A, 0, 0x0E, 0x17, 0x14, 0x11, 0x1A, 0x1B, 0x20, 0x23,
                               0x26, 0x27, 0x28, 0x2A, 0x2C, 0x2B]),
    "HasFieldMarshal": (1, [4, 8]),
    "HasDeclSecurity": (2, [2, 6, 0x20]),
    "MemberRefParent": (3, [2, 1, 0x1A, 6, 0x1B]),
    "HasSemantics": (1, [0x14, 0x17]),
    "MethodDefOrRef": (1, [6, 0x0A]),
    "MemberForwarded": (1, [4, 6]),
    "Implementation": (2, [0x26, 0x23, 0x27]),
    "CustomAttributeType": (3, [None, None, 6, 0x0A, None]),
    "ResolutionScope": (2, [0, 0x1A, 0x23, 1]),
    "TypeOrMethodDef": (1, [2, 6]),
}
TABLES = {
    0x00: ["u2", "S", "G", "G", "G"], 0x01: ["C:ResolutionScope", "S", "S"],
    0x02: ["u4", "S", "S", "C:TypeDefOrRef", "T:4", "T:6"], 0x03: ["T:4"], 0x04: ["u2", "S", "B"],
    0x05: ["T:6"], 0x06: ["u4", "u2", "u2", "S", "B", "T:8"], 0x07: ["T:8"], 0x08: ["u2", "u2", "S"],
    0x09: ["T:2", "C:TypeDefOrRef"], 0x0A: ["C:MemberRefParent", "S", "B"],
    0x0B: ["u2", "C:HasConstant", "B"], 0x0C: ["C:HasCustomAttribute", "C:CustomAttributeType", "B"],
    0x0D: ["C:HasFieldMarshal", "B"], 0x0E: ["u2", "C:HasDeclSecurity", "B"], 0x0F: ["u2", "u4", "T:2"],
    0x10: ["u4", "T:4"], 0x11: ["B"], 0x12: ["T:2", "T:20"], 0x13: ["T:20"],
    0x14: ["u2", "S", "C:TypeDefOrRef"], 0x15: ["T:2", "T:23"], 0x16: ["T:23"], 0x17: ["u2", "S", "B"],
    0x18: ["u2", "T:6", "C:HasSemantics"], 0x19: ["T:2", "C:MethodDefOrRef", "C:MethodDefOrRef"],
    0x1A: ["S"], 0x1B: ["B"], 0x1C: ["u2", "C:MemberForwarded", "S", "T:26"], 0x1D: ["u4", "T:4"],
    0x1E: ["u4", "u4"], 0x1F: ["u4"], 0x20: ["u4", "u2", "u2", "u2", "u2", "u4", "B", "S", "S"],
    0x21: ["u4"], 0x22: ["u4", "u4", "u4"], 0x23: ["u2", "u2", "u2", "u2", "u4", "B", "S", "S", "B"],
    0x24: ["u4", "T:35"], 0x25: ["u4", "u4", "u4", "T:35"], 0x26: ["u4", "S", "B"],
    0x27: ["u4", "u4", "S", "S", "C:Implementation"], 0x28: ["u4", "u4", "S", "C:Implementation"],
    0x29: ["T:2", "T:2"], 0x2A: ["u2", "u2", "C:TypeOrMethodDef", "S"], 0x2B: ["C:MethodDefOrRef", "B"],
    0x2C: ["T:42", "C:TypeDefOrRef"],
}
MACHINES = {0x14C: "x86", 0x8664: "x64", 0x1C0: "ARM", 0xAA64: "ARM64", 0x200: "IA64"}


def _u(d, off, n):
    if off < 0 or off + n > len(d):
        raise DllError("Offset di luar file (file terpotong/rusak)")
    return int.from_bytes(d[off:off + n], "little")


def _read_cu(b, p):
    b0 = b[p]
    if b0 & 0x80 == 0:
        return b0, p + 1
    if b0 & 0xC0 == 0x80:
        return ((b0 & 0x3F) << 8) | b[p + 1], p + 2
    return ((b0 & 0x1F) << 24) | (b[p + 1] << 16) | (b[p + 2] << 8) | b[p + 3], p + 4


class Metadata:
    def __init__(self, data):
        self.d = data
        if data[:2] != b"MZ":
            raise DllError("Bukan file PE (tidak diawali 'MZ').")
        pe = _u(data, 0x3C, 4)
        if data[pe:pe + 4] != b"PE\0\0":
            raise DllError("Signature PE tidak valid.")
        coff = pe + 4
        self.machine = MACHINES.get(_u(data, coff, 2), hex(_u(data, coff, 2)))
        nsec, optsz = _u(data, coff + 2, 2), _u(data, coff + 16, 2)
        opt = coff + 20
        magic = _u(data, opt, 2)
        if magic == 0x10B:
            ddoff, self.pe_kind = opt + 96, "PE32"
        elif magic == 0x20B:
            ddoff, self.pe_kind = opt + 112, "PE32+"
        else:
            raise DllError("Optional header PE tidak dikenal.")
        self.sections = []
        for i in range(nsec):
            o = opt + optsz + i * 40
            vs, va, rs, rp = _u(data, o + 8, 4), _u(data, o + 12, 4), _u(data, o + 16, 4), _u(data, o + 20, 4)
            self.sections.append((va, max(vs, rs), rp))
        cli_rva = _u(data, ddoff + 14 * 8, 4)
        if cli_rva == 0:
            raise DllError("Bukan assembly .NET (tidak ada CLI header; kemungkinan DLL native).")
        cli = self._off(cli_rva)
        md = self._off(_u(data, cli + 8, 4))
        if _u(data, md, 4) != 0x424A5342:
            raise DllError("Signature metadata (BSJB) tidak ditemukan.")
        vlen = _u(data, md + 12, 4)
        self.version = data[md + 16: md + 16 + vlen].split(b"\0")[0].decode("ascii", "replace")
        p = md + 16 + vlen + 2
        nst = _u(data, p, 2)
        p += 2
        self.streams = {}
        for _ in range(nst):
            off, size = _u(data, p, 4), _u(data, p + 4, 4)
            q = p + 8
            e = data.index(b"\0", q)
            name = data[q:e].decode("ascii", "replace")
            self.streams[name] = (md + off, size)
            p = q + ((e - q + 1 + 3) // 4) * 4
        if "#~" not in self.streams:
            raise DllError("Stream tabel metadata '#~' tidak ada (format '#-' / ENC tidak didukung).")
        self.str_off = self.streams.get("#Strings", (0, 0))[0]
        self.blob_off = self.streams.get("#Blob", (0, 0))[0]
        self._parse_tables()
        self._cache = {}

    def _off(self, rva):
        for va, size, rp in self.sections:
            if va <= rva < va + size:
                return rp + rva - va
        raise DllError("RVA tidak berada di section manapun.")

    def _parse_tables(self):
        d = self.d
        ts = self.streams["#~"][0]
        self.heap = d[ts + 6]
        valid = _u(d, ts + 8, 8)
        p = ts + 24
        self.counts = {}
        for bit in range(64):
            if valid >> bit & 1:
                self.counts[bit] = _u(d, p, 4)
                p += 4

        def idx(t):
            return 4 if self.counts.get(t, 0) >= 65536 else 2

        def coded(name):
            bits, tabs = CODED[name]
            mx = max(self.counts.get(t, 0) for t in tabs if t is not None)
            return 4 if mx >= (1 << (16 - bits)) else 2

        self.cols, self.offs = {}, {}
        pos = p
        for t in sorted(self.counts):
            if t not in TABLES:
                if self.counts[t]:
                    break
                continue
            cols = []
            for c in TABLES[t]:
                if c == "u2":
                    cols.append(2)
                elif c == "u4":
                    cols.append(4)
                elif c == "S":
                    cols.append(4 if self.heap & 1 else 2)
                elif c == "G":
                    cols.append(4 if self.heap & 2 else 2)
                elif c == "B":
                    cols.append(4 if self.heap & 4 else 2)
                elif c.startswith("T:"):
                    cols.append(idx(int(c[2:])))
                else:
                    cols.append(coded(c[2:]))
            self.cols[t], self.offs[t] = cols, pos
            pos += sum(cols) * self.counts[t]
        if pos > len(d):
            raise DllError("Tabel metadata melewati akhir file (file terpotong/rusak).")

    def rows(self, t):
        if t in getattr(self, "_cache", {}):
            return self._cache[t]
        out = []
        if t in self.cols:
            cols, off, d = self.cols[t], self.offs[t], self.d
            rs = sum(cols)
            for r in range(self.counts[t]):
                p = off + r * rs
                row = []
                for sz in cols:
                    row.append(int.from_bytes(d[p:p + sz], "little"))
                    p += sz
                out.append(tuple(row))
        if hasattr(self, "_cache"):
            self._cache[t] = out
        return out

    def string(self, i):
        s = self.str_off + i
        return self.d[s: self.d.index(b"\0", s)].decode("utf-8", "replace")

    def blob(self, i):
        p = self.blob_off + i
        ln, p = _read_cu(self.d, p)
        return self.d[p:p + ln]

    def decode(self, name, v):
        bits, tabs = CODED[name]
        tag, row = v & ((1 << bits) - 1), v >> bits
        return (tabs[tag] if tag < len(tabs) else None), row


def analyze_dll(data, name="(dll)"):
    md = Metadata(data)
    res = {"file": name, "size": len(data), "parser": "builtin ECMA-335 metadata reader (bukan decompiler)",
           "is_dotnet": True, "pe_format": md.pe_kind, "machine": md.machine,
           "metadata_runtime_version": md.version, "confidence": HIGH, "notes": []}
    asm = md.rows(0x20)
    if asm:
        a = asm[0]
        res["assembly"] = {"name": md.string(a[7]), "version": "%d.%d.%d.%d" % a[1:5],
                           "culture": md.string(a[8]) or "neutral"}
    else:
        res["assembly"] = {"name": NOT_AVAILABLE, "version": NOT_AVAILABLE}
    modrows = md.rows(0)
    res["module_name"] = md.string(modrows[0][1]) if modrows else NOT_AVAILABLE
    arefs = md.rows(0x23)
    res["referenced_assemblies"] = [{"name": md.string(r[6]), "version": "%d.%d.%d.%d" % r[0:4]} for r in arefs]
    trefs, tdefs = md.rows(1), md.rows(2)

    def aref_name(row):
        return md.string(arefs[row - 1][6]) if 0 < row <= len(arefs) else None

    def tref_full(row, depth=0):
        if not (0 < row <= len(trefs)) or depth > 8:
            return "UNKNOWN"
        scope, n, ns = trefs[row - 1]
        tbl, srow = md.decode("ResolutionScope", scope)
        nm = md.string(n)
        if tbl == 1:
            return tref_full(srow, depth + 1) + "+" + nm
        return (md.string(ns) + "." if md.string(ns) else "") + nm

    def tref_asm(row, depth=0):
        if not (0 < row <= len(trefs)) or depth > 8:
            return None
        tbl, srow = md.decode("ResolutionScope", trefs[row - 1][0])
        if tbl == 0x23:
            return aref_name(srow)
        if tbl == 1:
            return tref_asm(srow, depth + 1)
        return res["assembly"]["name"] if tbl == 0 else "(moduleref)"

    nested = {r[0]: r[1] for r in md.rows(0x29)}

    def tdef_full(row, depth=0):
        if not (0 < row <= len(tdefs)) or depth > 8:
            return "UNKNOWN"
        r = tdefs[row - 1]
        nm, ns = md.string(r[1]), md.string(r[2])
        if row in nested:
            return tdef_full(nested[row], depth + 1) + "+" + nm
        return (ns + "." if ns else "") + nm

    def coded_name(v):
        tbl, row = md.decode("TypeDefOrRef", v)
        if row == 0:
            return None
        if tbl == 2:
            return tdef_full(row)
        if tbl == 1:
            return tref_full(row)
        return "UNKNOWN (generic instantiation; blob tidak didekode)"

    seen, rtypes = set(), []
    for i, r in enumerate(trefs, 1):
        full = tref_full(i)
        key = (full, tref_asm(i))
        if key not in seen and len(rtypes) < MAX_REFS:
            seen.add(key)
            rtypes.append({"type": full, "assembly": key[1]})
    res["referenced_types"] = rtypes
    rmem = []
    for r in md.rows(0x0A):
        tbl, row = md.decode("MemberRefParent", r[0])
        if tbl == 1 and len(rmem) < MAX_REFS:
            rmem.append({"type": tref_full(row), "member": md.string(r[1]), "assembly": tref_asm(row)})
    res["referenced_members"] = rmem
    if len(rtypes) >= MAX_REFS or len(rmem) >= MAX_REFS:
        res["notes"].append("referenced_types/members dipotong di %d entri." % MAX_REFS)

    # target framework (custom attribute di level assembly)
    attrs, tfm = [], NOT_AVAILABLE
    mrefs = md.rows(0x0A)
    for r in md.rows(0x0C):
        ptbl, _prow = md.decode("HasCustomAttribute", r[0])
        if ptbl != 0x20:
            continue
        ctbl, crow = md.decode("CustomAttributeType", r[1])
        if ctbl == 0x0A and 0 < crow <= len(mrefs):
            ptbl2, prow2 = md.decode("MemberRefParent", mrefs[crow - 1][0])
            if ptbl2 == 1:
                an = tref_full(prow2)
                attrs.append(an)
                if an.endswith("TargetFrameworkAttribute"):
                    try:
                        b = md.blob(r[2])
                        ln, p = _read_cu(b, 2)
                        tfm = b[p:p + ln].decode("utf-8", "replace")
                    except Exception:
                        tfm = "UNKNOWN (blob atribut tidak terbaca)"
    res["target_framework"] = tfm
    res["assembly_attributes"] = attrs
    if tfm == NOT_AVAILABLE:
        res["notes"].append("Target framework tidak tercatat (tidak ada TargetFrameworkAttribute); "
                            "lihat metadata_runtime_version.")

    # tipe publik
    def tdef_public(row, depth=0):
        vis = tdefs[row - 1][0] & 7
        if vis == 1:
            return True
        if vis == 2 and row in nested and depth < 8:
            return tdef_public(nested[row], depth + 1)
        return False

    fields, methods = md.rows(4), md.rows(6)
    props, pmap = md.rows(0x17), md.rows(0x15)
    n = len(tdefs)
    sem = {}
    for s in md.rows(0x18):
        tbl, row = md.decode("HasSemantics", s[2])
        if tbl == 0x17:
            sem.setdefault(row, []).append((s[0], s[1]))
    prop_owner = {}
    for k, pm in enumerate(pmap):
        end = pmap[k + 1][1] if k + 1 < len(pmap) else len(props) + 1
        for pr in range(pm[1], end):
            prop_owner[pr] = pm[0]

    def meth_info(mrow):
        m = methods[mrow - 1]
        pc = None
        try:
            sig = md.blob(m[4])
            p = 1
            if sig[0] & 0x10:
                _, p = _read_cu(sig, p)
            pc, _ = _read_cu(sig, p)
        except Exception:
            pass
        return m, pc

    public_types, truncated = [], False
    for ti in range(1, n + 1):
        t = tdefs[ti - 1]
        if not tdef_public(ti):
            continue
        if len(public_types) >= MAX_TYPES:
            truncated = True
            break
        flags = t[0]
        base = coded_name(t[3])
        kind = "interface" if flags & 0x20 else "class"
        if base in ("System.Enum",):
            kind = "enum"
        elif base == "System.ValueType":
            kind = "struct"
        elif base in ("System.MulticastDelegate", "System.Delegate"):
            kind = "delegate"
        nm = md.string(t[1])
        f_end = tdefs[ti][4] if ti < n else len(fields) + 1
        m_end = tdefs[ti][5] if ti < n else len(methods) + 1
        mlist, flist = [], []
        for mr in range(t[5], m_end):
            m, pc = meth_info(mr)
            if m[2] & 7 == 6:
                mlist.append({"name": md.string(m[3]), "param_count": pc, "static": bool(m[2] & 0x10),
                              "virtual": bool(m[2] & 0x40), "abstract": bool(m[2] & 0x400),
                              "signature": "NOT DECODED (hanya jumlah parameter)"})
        for fr in range(t[4], f_end):
            f = fields[fr - 1]
            if f[0] & 7 == 6:
                flist.append({"name": md.string(f[1]), "static": bool(f[0] & 0x10), "const": bool(f[0] & 0x40)})
        plist = []
        for pr, owner in prop_owner.items():
            if owner == ti:
                acc = {s: m for s, m in sem.get(pr, [])}
                pub = any(methods[m - 1][2] & 7 == 6 for m in acc.values())
                if pub:
                    plist.append({"name": md.string(props[pr - 1][1]),
                                  "getter": 2 in acc, "setter": 1 in acc})
        ifs = [coded_name(r[1]) for r in md.rows(9) if r[0] == ti] if len(md.rows(9)) < 200000 else []
        public_types.append({
            "name": tdef_full(ti), "kind": kind, "base_type": base, "interfaces": ifs,
            "abstract": bool(flags & 0x80), "sealed": bool(flags & 0x100),
            "static": bool(flags & 0x80 and flags & 0x100),
            "generic_arity": int(nm.split("`")[1]) if "`" in nm and nm.split("`")[1].isdigit() else 0,
            "public_methods": mlist, "public_properties": plist, "public_fields": flist})
    res["public_types"] = public_types
    res["summary"] = {"public_types": len(public_types), "typedefs_total": n,
                      "public_methods": sum(len(t["public_methods"]) for t in public_types),
                      "referenced_types": len(rtypes)}
    if truncated:
        res["notes"].append("public_types dipotong di %d tipe." % MAX_TYPES)
    res["notes"].append("Ini METADATA assembly, bukan source hasil decompile.")
    return res


def analyze_dll_safe(data, name):
    try:
        return analyze_dll(data, name)
    except DllError as ex:
        return {"file": name, "size": len(data), "is_dotnet": False, "error": str(ex), "confidence": HIGH,
                "notes": ["Analisis metadata gagal; tidak ada data yang bisa diklaim."]}
    except Exception as ex:  # struktur tak terduga: jangan crash
        return {"file": name, "size": len(data), "is_dotnet": None,
                "error": "%s: %s" % (type(ex).__name__, ex), "confidence": HIGH,
                "notes": ["Parser metadata gagal pada file ini."]}


def try_decompile(dll_name, data, outdir):
    """Opsional: panggil ilspycmd bila ada di PATH. Hasilnya = HASIL DECOMPILE, bukan source asli."""
    import shutil
    import subprocess
    exe = shutil.which("ilspycmd")
    if not exe:
        return {"status": NOT_AVAILABLE, "reason": "ilspycmd tidak ada di PATH (fitur opsional)."}
    target = os.path.join(outdir, "decompiled", os.path.splitext(os.path.basename(dll_name))[0])
    tmp = os.path.join(target, "_input.dll")
    os.makedirs(target, exist_ok=True)
    with open(tmp, "wb") as f:
        f.write(data)
    try:
        r = subprocess.run([exe, "-p", "-o", target, tmp], capture_output=True, text=True, timeout=900)
        os.remove(tmp)
        return {"status": "OK" if r.returncode == 0 else "FAILED", "tool": "ilspycmd", "output_dir": target,
                "stderr": r.stderr[-500:], "note": "HASIL DECOMPILE ILSpy, bukan source asli."}
    except Exception as ex:
        return {"status": "FAILED", "reason": "%s: %s" % (type(ex).__name__, ex)}
