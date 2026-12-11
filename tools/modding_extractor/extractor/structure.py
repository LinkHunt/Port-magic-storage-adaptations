"""Struktur folder/file mod, klasifikasi file, tree, dan source map."""
from __future__ import annotations

import os

ASSET_EXT = {".png", ".jpg", ".jpeg", ".gif", ".bmp", ".webp", ".ogg", ".wav", ".mp3", ".xnb", ".rawimg",
             ".fx", ".fxc", ".xwb", ".ttf", ".otf", ".mp4", ".dds", ".ico"}
CONFIG_EXT = {".json", ".xml", ".csproj", ".sln", ".props", ".targets", ".config", ".txt", ".cfg", ".ini",
              ".toml", ".yaml", ".yml", ".md", ".hjson", ".lang", ".resx", ".editorconfig"}


def classify(path):
    ext = os.path.splitext(path)[1].lower()
    if ext == ".cs":
        return "csharp"
    if ext == ".dll":
        return "dll"
    if ext in ASSET_EXT:
        return "asset"
    if ext in CONFIG_EXT or os.path.basename(path).lower() in ("build.txt", "description.txt"):
        return "config"
    return "other"


def build_structure(source):
    files = [{"path": e.path, "size": e.size, "category": classify(e.path), "ext": e.ext}
             for e in sorted(source.entries, key=lambda e: e.path)]
    dirs = set(source.dirs)
    for f in files:
        parts = f["path"].split("/")[:-1]
        for i in range(1, len(parts) + 1):
            dirs.add("/".join(parts[:i]))
    counts = {}
    for f in files:
        counts[f["category"]] = counts.get(f["category"], 0) + 1
    return {"input": source.path, "input_kind": source.kind,
            "summary": {"files": len(files), "directories": len(dirs),
                        "total_bytes": sum(f["size"] for f in files), "by_category": counts},
            "directories": sorted(dirs), "files": files, "warnings": source.warnings}


def _human(n):
    for u in ("B", "KB", "MB", "GB"):
        if n < 1024 or u == "GB":
            return ("%d %s" % (n, u)) if u == "B" else ("%.1f %s" % (n, u))
        n /= 1024.0


def render_tree(source):
    tree = {}
    for e in source.entries:
        node = tree
        parts = e.path.split("/")
        for p in parts[:-1]:
            node = node.setdefault(p, {})
        node[parts[-1]] = e
    for d in source.dirs:
        node = tree
        for p in d.split("/"):
            node = node.setdefault(p, {})
    lines = [source.name + "/" if source.kind == "dir" else source.name]
    tag = {"csharp": "cs", "dll": "dll", "asset": "asset", "config": "cfg", "other": "?"}

    def walk(node, prefix):
        items = sorted(node.items(), key=lambda kv: (not isinstance(kv[1], dict), kv[0].lower()))
        for i, (name, val) in enumerate(items):
            last = i == len(items) - 1
            branch = "└── " if last else "├── "
            if isinstance(val, dict):
                lines.append(prefix + branch + name + "/")
                walk(val, prefix + ("    " if last else "│   "))
            else:
                lines.append("%s%s%s  (%s) [%s]" % (prefix, branch, name, _human(val.size), tag[classify(val.path)]))

    walk(tree, "")
    return "\n".join(lines)


def build_source_map(project, extra_counts):
    files = {}
    for pf in project.files:
        files[pf["path"]] = {
            "lines": pf["lines"], "bytes": pf["bytes"],
            "namespaces": [n["name"] for n in pf["namespaces"]],
            "using_count": len(pf["usings"]),
            "types": [{"name": t["full_name"], "kind": t["kind"], "start_line": t["line"],
                       "end_line": t["end_line"], "members": len(t["members"])} for t in pf["types"]],
            "findings": {k: v.get(pf["path"], 0) for k, v in extra_counts.items()},
        }
    return {"note": "Peta source: file -> namespace -> tipe -> rentang baris. 'findings' = jumlah temuan per file.",
            "parse_errors": project.errors, "files": files}
