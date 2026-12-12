"""Resolusi tipe receiver C# berbasis deklarasi source yang sudah diparse.

Resolver konservatif: hanya mengembalikan tipe jika ada deklarasi yang dapat ditelusuri.
Tidak menjalankan kode dan tidak menebak tipe dari nama variabel.
"""
from __future__ import annotations

import re

from .csharp import simple_name


_TYPE = r"[A-Za-z_][\w.]*(?:\s*<[^;{}()]*>)?(?:\s*\[\])?(?:\s*\?)?"
_LOCAL_VAR = re.compile(
    r"(?<![\w.])(?P<type>var|" + _TYPE + r")\s+(?P<name>[A-Za-z_]\w*)\s*(?P<tail>=\s*[^;\n]+|;|,|\))"
)
_NEW = re.compile(r"\bnew\s+(" + _TYPE + r")")
_CAST = re.compile(r"\(\s*(" + _TYPE + r")\s*\)")
_CHAIN = re.compile(r"[A-Za-z_]\w*")


def _clean_type(value):
    value = re.sub(r"\b(?:ref|out|in|params|this|scoped)\s+", "", value or "").strip()
    value = re.sub(r"\s+", "", value)
    value = value.rstrip("?")
    while value.endswith("[]"):
        value = value[:-2]
    return value or None


def _simple(value):
    value = _clean_type(value)
    if not value:
        return None
    if "<" in value:
        value = value.split("<", 1)[0]
    return value.split(".")[-1]


class SourceTypeResolver:
    """Resolve variable/parameter/member receiver types inside a parsed project."""

    def __init__(self, project):
        self.project = project
        self.types_by_full = {t["full_name"]: t for t in project.types}
        self.types_by_simple = project.by_simple

    def _owner_type(self, owner):
        if not owner:
            return None
        if owner in self.types_by_full:
            return self.types_by_full[owner]
        matches = self.types_by_simple.get(owner.split(".")[-1], [])
        return matches[0] if len(matches) == 1 else None

    def _member_type(self, owner_type, name):
        if not owner_type:
            return None
        candidates = [owner_type]
        seen = {owner_type["full_name"]}
        queue = list(owner_type.get("bases", []))
        while queue:
            base = _simple(queue.pop(0))
            for t in self.types_by_simple.get(base, []):
                if t["full_name"] in seen:
                    continue
                seen.add(t["full_name"])
                candidates.append(t)
                queue.extend(t.get("bases", []))
        found = []
        for t in candidates:
            for member in t.get("members", []):
                if member.get("name") == name and member.get("kind") in ("field", "property"):
                    typ = _clean_type(member.get("type"))
                    if typ:
                        found.append(typ)
        unique = sorted(set(found))
        return unique[0] if len(unique) == 1 else None

    def _method(self, pf, owner, member_name):
        if not owner or not member_name:
            return None
        t = self._owner_type(owner)
        if not t:
            return None
        matches = [m for m in t["members"] if m.get("name") == member_name and
                   m.get("kind") in ("method", "constructor")]
        if len(matches) == 1:
            return matches[0]
        return None

    def _local_type(self, pf, pos, owner, member_name, variable):
        method = self._method(pf, owner, member_name)
        if method:
            for param in method.get("params", []):
                if param.get("name") == variable:
                    return _clean_type(param.get("type")), "parameter"

        # Find the nearest preceding local declaration in this method's source span.
        if method and method.get("_span"):
            start, end = method["_span"]
            end = min(end, pos)
            source = pf["_masked"][start:end]
            declarations = []
            for mt in _LOCAL_VAR.finditer(source):
                if mt.group("name") != variable:
                    continue
                declared = mt.group("type")
                tail = mt.group("tail")
                if declared == "var":
                    nm = _NEW.search(tail)
                    cast = _CAST.search(tail)
                    inferred = nm.group(1) if nm else (cast.group(1) if cast else None)
                    if inferred:
                        declarations.append((mt.start(), _clean_type(inferred)))
                else:
                    declarations.append((mt.start(), _clean_type(declared)))
            if declarations:
                declarations.sort()
                typ = declarations[-1][1]
                if typ:
                    return typ, "local"

        # Fields and properties are visible throughout the containing type.
        owner_type = self._owner_type(owner)
        typ = self._member_type(owner_type, variable)
        if typ:
            return typ, "field/property"
        return None, None

    def resolve(self, pf, pos, chain, kind):
        """Return resolved receiver type (the type before the final member/call)."""
        names = _CHAIN.findall(chain or "")
        if not names:
            return None
        owner, member_name = self._locate(pf, pos)
        root = names[0]
        if root in ("this", "base"):
            current = owner
            origin = root
        else:
            typ, origin = self._local_type(pf, pos, owner, member_name, root)
            if not typ:
                # A uniquely named source type can be used as a static receiver.
                matches = self.types_by_simple.get(root, [])
                if len(matches) == 1:
                    typ, origin = matches[0]["full_name"], "source type"
            current = typ

        if not current:
            return None
        # Resolve each intermediate member for chains such as operation.item.type.
        for part in names[1:-1]:
            owner_type = self._owner_type(current)
            current = self._member_type(owner_type, part)
            if not current:
                return None

        # For a standalone member access chain, the final segment is the member,
        # so current is already its receiver type. For invocations this is identical.
        simple = _simple(current)
        if not simple:
            return None
        return {"type": current, "simple_type": simple, "confidence": "MEDIUM",
                "source": origin, "receiver": ".".join(names[:-1]) or root}

    @staticmethod
    def _locate(pf, pos):
        from .csharp import locate
        return locate(pf, pos)
