"""Pembuat API_REPORT.md."""
from __future__ import annotations

from .common import TOOL_NAME, TOOL_VERSION

LIMIT = 150


def _c(s):
    return str(s).replace("|", "\\|").replace("\n", " ")


def _flat(group):
    out = []
    for g in group.values():
        out += g["verified"] + g["unverified"]
    return out


def _table(rows, headers):
    if not rows:
        return "_(kosong)_\n"
    out = ["| " + " | ".join(headers) + " |", "|" + "---|" * len(headers)]
    out += ["| " + " | ".join(_c(x) for x in r) + " |" for r in rows]
    return "\n".join(out) + "\n"


def build_report(res):
    m = res["_meta"]
    L = ["# API Report", "", "Dibuat oleh %s %s pada %s" % (TOOL_NAME, TOOL_VERSION, m["generated_at"]),
         "", "- Input: `%s` (%s)" % (m["input"], m["input_kind"]),
         "- Analisis statis saja: kode mod **tidak dijalankan**, input **tidak diubah**.",
         "- Confidence: HIGH = struktur sintaks/metadata langsung, MEDIUM = pola kuat, LOW = regex/teks (dugaan).",
         "- Semua entri adalah *penggunaan/deklarasi di mod*, bukan bukti bahwa API ada di BunnyLoader (lihat bagian Compatibility).", ""]
    mf = res.get("manifest")
    if mf:
        L += ["## Manifest", ""]
        if not mf.get("manifests"):
            L += ["manifest.json: NOT AVAILABLE", ""]
        for x in mf["manifests"][:3]:
            if not x["parse_ok"]:
                L += ["`%s`: gagal dibaca - %s" % (x["path"], x["error"]), ""]
                continue
            rows = [(k, v["value"], v["source_key"] or "-", v["line"] or "-") for k, v in x["fields"].items()]
            L += ["`%s`" % x["path"], "", _table(rows, ["Field", "Nilai", "Key sumber", "Baris"])]
            if x["unrecognized_fields"]:
                L += ["Field tidak dikenal: " + ", ".join("`%s`" % u["key"] for u in x["unrecognized_fields"][:30]), ""]
    st = res.get("structure")
    if st:
        s = st["summary"]
        L += ["## Struktur", "", "%d file, %d folder, %d byte. Per kategori: %s" % (
            s["files"], s["directories"], s["total_bytes"], s["by_category"]), ""]
    cl = res.get("classes")
    if cl:
        items = cl["verified"] + cl["unverified"]
        L += ["## Class (%d)" % len(items), "", _table(
            [(i["full_name"], i["type_kind"], ",".join(i["flags"]) or "-", ", ".join(i["bases_declared"]) or "-",
              "%s:%d" % (i["file"], i["line"])) for i in items[:LIMIT]], ["Tipe", "Jenis", "Flag", "Base", "Lokasi"])]
    hk = res.get("hooks")
    if hk:
        L += ["## Hooks", "", "Ringkasan: %s" % hk["summary"].get("by_kind", {}), ""]
        for cat, g in hk["by_category"].items():
            L += ["### %s (%d)" % (cat, g["count"]), ""]
            for title, lst in (("Terverifikasi sintaks (HIGH)", g["verified"]), ("Dugaan (MEDIUM/LOW)", g["unverified"])):
                if lst:
                    L += ["**%s**" % title, "", _table(
                        [(i["kind"], i["name"], i["confidence"], "%s:%d" % (i["file"], i["line"]), i["snippet"])
                         for i in lst[:LIMIT]], ["Jenis", "Nama", "Conf", "Lokasi", "Bukti"])]
    rg = res.get("registrations")
    if rg:
        L += ["## Registrasi", ""]
        for k, g in rg["by_kind"].items():
            rows = [(i["confidence"], "%s:%d" % (i["file"], i["line"]), i["snippet"]) for i in g["verified"] + g["unverified"]]
            L += ["### %s (%d)" % (k, g["count"]), "", _table(rows[:LIMIT], ["Conf", "Lokasi", "Bukti"])]
        L += ["### Content class", "", rg["content_classes_note"], "", _table(
            [(i["full_name"], i["base_type"], i["registration_status"], ", ".join(i["referenced_in_registration_calls"]) or "-")
             for i in rg["content_classes"][:LIMIT]], ["Class", "Base", "Status registrasi", "Dirujuk di"])]
    lc = res.get("lifecycle")
    if lc:
        L += ["## Lifecycle", ""]
        for k, g in lc["by_class_type"].items():
            L += ["### %s" % k, "", _table([(i["name"], i["owner"], "override" if i["is_override"] else "bukan override",
                                              i["confidence"], "%s:%d" % (i["file"], i["line"]))
                                             for i in g["verified"] + g["unverified"]], ["Method", "Class", "Jenis", "Conf", "Lokasi"])]
    ap = res.get("api_usage")
    if ap:
        s = ap["summary"]
        L += ["## API Usage", "", "%d kemunculan, %d API unik. Per jenis: %s%s" % (
            s["occurrences"], s["unique_apis"], s["by_kind"], " (DIPOTONG)" if s["truncated"] else ""), "",
            _table([(u["api"], u["kind"], u["count"], u["confidence"], u["signature"],
                     "%s:%d" % (u["first_occurrences"][0]["file"], u["first_occurrences"][0]["line"]))
                    for u in ap["unique"][:LIMIT]], ["API", "Jenis", "Jumlah", "Conf", "Signature", "Pertama"]),
            "_Daftar lengkap ada di api_usage.json._", ""]
    dp = res.get("dependencies")
    if dp:
        L += ["## Dependency", "", "- Dari manifest: %d kelompok" % len(dp["manifest_dependencies"]),
              "- Referensi build/csproj: %d" % (len(dp["build_file_references"]) + len(dp["project_file_references"])),
              "- Namespace eksternal (dugaan): " + (", ".join("`%s`" % n["namespace"] for n in dp["external_namespaces"][:30]) or "-"),
              "- Library pihak ketiga dari DLL (dugaan): " + (", ".join(sorted({t["name"] for t in dp["third_party_libraries"]})) or "-"), ""]
    dl = res.get("dll_analysis")
    if dl:
        L += ["## DLL", ""]
        if not dl["dlls"]:
            L += ["NOT AVAILABLE (tidak ada .dll di input)", ""]
        for d in dl["dlls"]:
            if d.get("error"):
                L += ["- `%s`: %s" % (d["file"], d["error"])]
            else:
                L += ["- `%s`: %s %s, target framework: %s, %d tipe publik, %d referensi assembly" % (
                    d["file"], d["assembly"]["name"], d["assembly"]["version"], d["target_framework"],
                    d["summary"]["public_types"], len(d["referenced_assemblies"]))]
        L += [""]
    cp = res.get("compatibility")
    if cp:
        s = cp["summary"]
        L += ["## Compatibility", "", "Referensi: `%s`" % cp["reference_path"], "",
              "MATCH %d | POSSIBLE MISMATCH %d | MISSING %d | UNKNOWN %d (dikecualikan: %d lokal/definisi)" % (
                  s["MATCH"], s["POSSIBLE MISMATCH"], s["MISSING"], s["UNKNOWN"], s["excluded_local_or_definitions"]), "",
              _table([(r["api"], r["status"], r["confidence"], r["reason"]) for r in cp["results"]
                      if r["status"] != "MATCH"][:LIMIT], ["API", "Status", "Conf", "Alasan"]),
              "Sumber pembanding: " + ", ".join("`%s`" % x.get("source", "?") for x in cp["reference_sources"][:20]), ""]
    if res["_errors"]:
        L += ["## Peringatan / error", ""] + ["- " + _c(e) for e in res["_errors"][:50]] + [""]
    L += ["## Batasan", "",
          "- Tidak ada AST C# penuh: parser adalah pemindai ringan; string interpolasi `$\"{...}\"` dan kode di blok `#if` ganda dapat terlewat/terhitung dobel.",
          "- Property vs field tidak dapat dibedakan dari sintaks; ditandai `member_access`.",
          "- Signature API eksternal selalu UNKNOWN kecuali dari referensi (--compare).", ""]
    return "\n".join(L)
