"""Kumpulan hasil parse seluruh file .cs dalam satu mod + resolusi pewarisan lokal."""
from __future__ import annotations

from .csharp import parse_file, simple_name
from .knowledge import BASE_CATEGORY, CONTENT_BASES


class Project:
    def __init__(self, source):
        self.source = source
        self.files = []
        self.errors = []
        for e in source.entries:
            if e.ext != ".cs":
                continue
            try:
                self.files.append(parse_file(e.path, e.text()))
            except Exception as ex:  # file rusak jangan menghentikan analisis
                self.errors.append({"file": e.path, "error": "%s: %s" % (type(ex).__name__, ex)})
        self.types = [t for pf in self.files for t in pf["types"]]
        self.by_simple = {}
        self.local_methods = {}
        self.event_names = set()
        self.ext_methods = {}
        for t in self.types:
            self.by_simple.setdefault(t["name"], []).append(t)
            for m in t["members"]:
                if m["kind"] in ("method", "constructor"):
                    self.local_methods.setdefault(m["name"].split(".")[-1], []).append(m)
                if m["kind"] in ("event", "delegate"):
                    self.event_names.add(m["name"])
                if (m["kind"] == "method" and t["is_static"] and m["params"] and m["params"][0].get("this")):
                    self.ext_methods.setdefault(m["name"], []).append(m)
        self.local_type_names = set(self.by_simple)
        self.local_namespaces = {t["namespace"] for t in self.types if t["namespace"]}
        self._anc = {}

    def ancestors(self, t):
        key = t["full_name"]
        if key in self._anc:
            return self._anc[key]
        out, seen, queue = [], {key}, list(t["bases"])
        while queue:
            b = simple_name(queue.pop(0))
            if b and b not in out:
                out.append(b)
            for lt in self.by_simple.get(b, []):
                if lt["full_name"] not in seen:
                    seen.add(lt["full_name"])
                    queue.extend(lt["bases"])
        self._anc[key] = out
        return out

    def category(self, t):
        for a in self.ancestors(t):
            if a in BASE_CATEGORY:
                return BASE_CATEGORY[a], a
        return "Unknown", None

    def is_content(self, t):
        return any(a in CONTENT_BASES for a in self.ancestors(t))

    def file(self, path):
        for pf in self.files:
            if pf["path"] == path:
                return pf
        return None
