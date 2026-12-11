"""Ekstraktor: namespaces, classes, hooks, registrations, lifecycle."""
from __future__ import annotations

import re

from .common import HIGH, MEDIUM, LOW, UNKNOWN, ev
from .csharp import locate, simple_name, count_args
from .knowledge import (BASE_CATEGORY, CONTENT_BASES, HOOK_NAME_RE, LIFECYCLE_EXTRA, LIFECYCLE_REQUESTED,
                        NAME_CATEGORY_HINTS)


def _sig(m):
    ps = ", ".join(("%s %s" % (p["type"], p["name"])).strip() for p in m.get("params", []))
    return ("%s %s(%s)" % (m.get("type", ""), m["name"], ps)).strip()


# ---------------------------------------------------------------- namespaces
def extract_namespaces(project):
    by_file, all_using = {}, {}
    for pf in project.files:
        by_file[pf["path"]] = {"namespaces": pf["namespaces"], "usings": pf["usings"]}
        for u in pf["usings"]:
            all_using.setdefault(u["namespace"], []).append("%s:%d" % (pf["path"], u["line"]))
    declared = {}
    for t in project.types:
        if t["namespace"]:
            declared.setdefault(t["namespace"], set()).add(t["file"])
    return {"confidence": HIGH, "note": "Dari deklarasi namespace/using (struktur sintaks).",
            "declared_namespaces": {k: sorted(v) for k, v in sorted(declared.items())},
            "using_index": {k: all_using[k] for k in sorted(all_using)}, "by_file": by_file}


# ------------------------------------------------------------------- classes
def extract_classes(project):
    items = []
    for t in project.types:
        cat, base = project.category(t)
        related = project.is_content(t) or any(
            (t["namespace"] or "").startswith(p) for p in ("Terraria", "BunnyLoader"))
        flags = [k for k in ("abstract", "static", "sealed", "partial") if t["is_" + k]]
        items.append(ev(t["file"], t["line"], "type_declaration",
                        "%s %s %s" % (" ".join(t["modifiers"]), t["kind"], t["name"]), HIGH,
                        name=t["name"], full_name=t["full_name"], type_kind=t["kind"], flags=flags,
                        generic=bool(t["generic_params"]), generic_params=t["generic_params"],
                        namespace=t["namespace"], nested_in=t["parent_name"], end_line=t["end_line"],
                        bases_declared=t["bases"],
                        base_class_guess=next((b for b in t["bases"] if not re.match(r"I[A-Z]", simple_name(b)))
                                              if t["kind"] == "class" else None, None),
                        interfaces_guess=[b for b in t["bases"] if re.match(r"I[A-Z]", simple_name(b))],
                        local_ancestors=[a for a in project.ancestors(t) if a in project.local_type_names],
                        all_ancestors=project.ancestors(t), attributes=t["attrs"],
                        modding_category=cat, modding_base=base, loader_related=bool(related),
                        member_counts={k: sum(1 for m in t["members"] if m["kind"] == k)
                                       for k in sorted({m["kind"] for m in t["members"]})}))
    items.sort(key=lambda i: (not i["loader_related"], i["file"], i["line"]))
    return items


# --------------------------------------------------------------------- hooks
_SUB_RE = re.compile(r"(?P<lhs>[A-Za-z_][\w.]*(?:\[[^\]]*\])?)\s*(?P<op>\+=|-=)\s*(?P<rhs>[^;]{1,200}?)\s*;")
_HOOKREG_RE = re.compile(
    r"\b(?:MonoModHooks\.\w+|HookEndpointManager\.\w+|(?:IL)?Hook(?:Manager|Endpoint)?\.\w+|new\s+(?:IL)?Hook\b"
    r"|\w*Hooks?\.(?:Add|Register|Apply|Subscribe|Install)\w*)\s*(?:<[^>()]*>)?\s*\(")


def _cat_for(project, t, name):
    owner_cat, base = project.category(t)
    for cat, rx in NAME_CATEGORY_HINTS:
        if rx.search(name):
            return cat, owner_cat, base, "nama method cocok pola " + cat
    if owner_cat == "Mod lifecycle" or (owner_cat == "Unknown" and name in LIFECYCLE_REQUESTED):
        return ("Mod lifecycle" if owner_cat == "Mod lifecycle" else "Unknown"), owner_cat, base, "base class"
    return owner_cat, owner_cat, base, ("base class %s" % base) if base else "base class tidak dikenali"


def _cat_from_path(path):
    for key, cat in (("Player", "Player"), ("NPC", "NPC"), ("Item", "Item"), ("Projectile", "Projectile"),
                     ("TileEntity", "TileEntity"), ("Tile", "Tile"), ("WorldGen", "World"), ("Wld", "World"),
                     ("UI", "UI"), ("Net", "Network"), ("Main", "System")):
        if re.search(r"\b%s" % key, path):
            return cat
    return "Unknown"


def extract_hooks(project):
    items = []
    handlers = {}
    for pf in project.files:
        m = pf["_masked"]
        for mt in _SUB_RE.finditer(m):
            lhs, op, rhs = mt.group("lhs"), mt.group("op"), mt.group("rhs").strip()
            last = lhs.split(".")[-1]
            lam = "=>" in rhs or rhs.startswith("delegate")
            mg = re.fullmatch(r"[A-Za-z_][\w.]*(?:<[^<>]*>)?", rhs)
            dc = re.match(r"new\s+[\w.<>]+\s*\(\s*([A-Za-z_][\w.]*)\s*\)\s*$", rhs)
            if not (lam or mg or dc):
                continue
            kind, conf = None, MEDIUM
            if re.match(r"(On|IL)\.", lhs):
                kind = "detour_hook" if op == "+=" else "detour_unhook"
            elif last in project.event_names:
                kind = "event_subscription" if op == "+=" else "event_unsubscription"
            elif lam or dc or re.match(r"^On[A-Z]|(Event|Hook|Handler|Changed|Loaded|Updated|Click\w*)$", last):
                kind = "event_subscription" if op == "+=" else "event_unsubscription"
                conf = MEDIUM if (lam or dc) else LOW
                if lam and "." not in lhs and not re.match(r"^On[A-Z]", last) and last not in project.event_names:
                    continue  # kemungkinan operator += biasa pada variabel lokal
            else:
                continue
            h = (mg.group(0) if mg else (dc.group(1) if dc else None))
            if h and op == "+=":
                handlers.setdefault(h.split(".")[-1], []).append(lhs)
            line = pf["_li"].line(mt.start("lhs"))
            owner, member = locate(pf, mt.start("lhs"))
            cat = _cat_from_path(lhs) if kind.startswith("detour") else None
            if not cat or cat == "Unknown":
                ot = next((t for t in pf["types"] if t["full_name"] == owner), None)
                cat = project.category(ot)[0] if ot else "Unknown"
            items.append(ev(pf["path"], line, kind, pf["_li"].line_text(line), conf, category=cat,
                            name=lhs, handler=("lambda/anonymous" if lam else h), owner=owner, in_member=member,
                            note="Subscription/detour; BUKAN override. Keberadaan event/hook di BunnyLoader belum diverifikasi."))
        for mt in _HOOKREG_RE.finditer(m):
            line = pf["_li"].line(mt.start())
            owner, member = locate(pf, mt.start())
            items.append(ev(pf["path"], line, "hook_registration", pf["_li"].line_text(line), MEDIUM,
                            category="Unknown", name=mt.group(0).rstrip("( \t").strip(), owner=owner, in_member=member,
                            note="Pola pemanggilan hook-registration (regex); verifikasi manual."))
    for t in project.types:
        for mem in t["members"]:
            k = mem["kind"]
            if k in ("event", "delegate"):
                cat = project.category(t)[0]
                items.append(ev(t["file"], mem["line"], k + "_declaration", "%s %s %s" % (" ".join(mem["mods"]), mem["type"], mem["name"]),
                                HIGH, category=cat, name=mem["name"], owner=t["full_name"], base_type=project.category(t)[1]))
            elif k == "method" and "override" in mem["mods"]:
                cat, ocat, base, why = _cat_for(project, t, mem["name"])
                items.append(ev(t["file"], mem["line"], "override", "%s %s" % (" ".join(mem["mods"]), _sig(mem)), HIGH,
                                category=cat, name=mem["name"], owner=t["full_name"], base_type=base,
                                owner_category=ocat, category_reason=why,
                                declared_signature=_sig(mem) + "  (dari source mod, bukan dari API)",
                                base_method_verified=False,
                                note="Override terdeteksi dari sintaks; keberadaan method dasar di BunnyLoader BELUM diverifikasi (lihat --compare)."))
            elif k == "method" and HOOK_NAME_RE.match(mem["name"]):
                cat, ocat, base, why = _cat_for(project, t, mem["name"])
                if mem["name"] in handlers:
                    items.append(ev(t["file"], mem["line"], "event_handler_method", _sig(mem), MEDIUM, category=cat,
                                    name=mem["name"], owner=t["full_name"], base_type=base,
                                    subscribed_to=sorted(set(handlers[mem["name"]])),
                                    note="Method ini dipasang ke event/detour (lihat subscribed_to)."))
                else:
                    items.append(ev(t["file"], mem["line"], "possible_hook_by_name", _sig(mem), LOW, category=cat,
                                    name=mem["name"], owner=t["full_name"], base_type=base,
                                    note="Hanya cocok pola nama; BUKAN override sehingga belum tentu hook BunnyLoader."))
    return items


# ------------------------------------------------------------- registrations
REG_PATTERNS = [
    (re.compile(r"\bRegister(?:Item|Tile|Wall|NPC|Projectile|Buff|System|Mod|Recipe|Prefix|Content|Hook|Command|Player|Biome|Mount|Dust|Event|Packet|Handler)\w*(?:<[^<>()]*>)?\s*\("),
     "known_register_call", MEDIUM),
    (re.compile(r"\bAddContent(?:<[^<>()]*>)?\s*\("), "add_content", MEDIUM),
    (re.compile(r"\bCreateRecipe\s*\(|\bRecipe\s*\.\s*Create\w*\s*\(|\bnew\s+Recipe\b|\bAddRecipe\w*\s*\(|\bRecipeGroup\s*\.\s*Register\w*\s*\("),
     "recipe_registration", MEDIUM),
    (re.compile(r"\.\s*Register\s*\(\s*\)"), "register_call_no_args (resep/konten)", MEDIUM),
    (re.compile(r"\bModContent\s*\.\s*(\w+)(?:<[^<>()]*>)?\s*(\()?"), "modcontent_access", LOW),
    (re.compile(r"[\w.]*\bRegister\w*(?:<[^<>()]*>)?\s*\("), "generic_register_call", LOW),
    (re.compile(r"\b(?:Add|Load|Append|Install|Inject)\w*(?:Content|Registry|Handler|Hook)\w*(?:<[^<>()]*>)?\s*\("),
     "generic_content_add_call", LOW),
    (re.compile(r"\bRegistr(?:y|ies)\s*\.\s*\w+\s*\("), "registry_call", LOW),
]
_LOOKUPS = {"GetInstance", "Request", "HasAsset", "RequestIfExists", "GetModItem", "GetModNPC", "GetModTile",
            "GetModProjectile", "GetModBuff", "GetModPlayer"}


def extract_registrations(project):
    items, content, regtext = [], [], []
    for pf in project.files:
        m = pf["_masked"]
        used = set()
        for rx, kind, conf in REG_PATTERNS:
            for mt in rx.finditer(m):
                if any(mt.start() <= u < mt.end() or u == mt.start() for u in used):
                    continue
                pw = re.search(r"(\w+)\s*$", m[max(0, mt.start() - 24): mt.start()])
                if pw and pw.group(1) not in ("return", "await", "new", "yield", "else", "do", "case", "throw"):
                    continue  # kemungkinan deklarasi method (mis. 'override void AddRecipes()')
                if kind == "modcontent_access":
                    nm = mt.group(1)
                    if re.match(r"(Item|Tile|NPC|Projectile|Buff|Wall|Dust|Prefix)Type$", nm):
                        continue
                used.add(mt.start())
                line = pf["_li"].line(mt.start())
                owner, member = locate(pf, mt.start())
                args = m[mt.end(): mt.end() + 120].split(";")[0] if kind != "modcontent_access" else ""
                it = ev(pf["path"], line, kind, pf["_li"].line_text(line), conf, owner=owner, in_member=member,
                        matched=mt.group(0).strip(), arguments_preview=" ".join(args.split())[:100])
                if kind == "modcontent_access":
                    it["is_registration"] = "UNKNOWN (kemungkinan lookup/akses, bukan registrasi)" if mt.group(1) in _LOOKUPS \
                        else "UNKNOWN"
                items.append(it)
                regtext.append((pf["_li"].line_text(line), it))
        for t in pf["types"]:  # atribut registrasi di level tipe
            for a in t["attrs"]:
                if a.split(".")[-1] in ("Autoload", "AutoloadAttribute", "AutoloadEquip", "ExtendsFromMod",
                                        "JITWhenModsEnabled", "LegacyName"):
                    items.append(ev(t["file"], t["line"], "registration_attribute", "[%s] %s" % (a, t["name"]), HIGH,
                                    owner=t["full_name"], attribute=a,
                                    note="Atribut yang MEMPENGARUHI registrasi (mis. Autoload(false) = perlu registrasi manual); semantik di BunnyLoader belum diverifikasi."))
    for t in project.types:
        if not project.is_content(t):
            continue
        cat, base = project.category(t)
        refs = [i["file"] + ":" + str(i["line"]) for line, i in regtext
                if re.search(r"\b%s\b" % re.escape(t["name"]), line)]
        status = "UNKNOWN - registrasi tidak diverifikasi (turunan ModType BUKAN otomatis teregistrasi)"
        if t["is_abstract"]:
            status = "abstract - tidak bisa diregistrasi langsung (kemungkinan kelas dasar)"
        elif any(a.split(".")[-1] == "Autoload" for a in t["attrs"]):
            status = "ada atribut [Autoload] - cek argumennya; nilai/semantik belum diverifikasi"
        content.append(ev(t["file"], t["line"], "content_class", "class %s : %s" % (t["name"], ", ".join(t["bases"])), HIGH,
                          full_name=t["full_name"], base_type=base, category=cat,
                          referenced_in_registration_calls=refs[:5], registration_status=status))
    return items, content


# ----------------------------------------------------------------- lifecycle
def extract_lifecycle(project):
    names = set(LIFECYCLE_REQUESTED) | set(LIFECYCLE_EXTRA)
    items = []
    for t in project.types:
        cat, base = project.category(t)
        for mem in t["members"]:
            if mem["kind"] != "method" or mem["name"] not in names:
                continue
            ov = "override" in mem["mods"]
            conf = HIGH if ov else (MEDIUM if base else LOW)
            items.append(ev(t["file"], mem["line"], "lifecycle_method", "%s %s" % (" ".join(mem["mods"]), _sig(mem)), conf,
                            name=mem["name"], owner=t["full_name"], class_type=cat, base_type=base,
                            is_override=ov, in_requested_list=mem["name"] in LIFECYCLE_REQUESTED,
                            declared_signature=_sig(mem) + "  (dari source mod)",
                            note=None if ov else "Bukan override: nama cocok tapi belum tentu dipanggil oleh loader."))
    return items
