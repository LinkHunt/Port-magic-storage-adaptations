#!/usr/bin/env python3
"""
BunnyLoader API Inspector
Interactive CLI for searching BunnyLoader API documentation and
performing heuristic C# source audits.

This is a lexical / name-level audit tool, NOT a C# compiler or
semantic type-checker. FOUND_NAME only means the identifier appears
in the inspected documentation files. It does NOT prove signature,
overload, parameter, or runtime compatibility.
"""

from __future__ import annotations

import argparse
import json
import os
import re
import sys
import time
from datetime import datetime
from pathlib import Path
from typing import Any, Dict, List, Optional, Tuple

# Force line-buffered stdout so progress messages appear immediately on Termux
try:
    sys.stdout.reconfigure(line_buffering=True)  # type: ignore[attr-defined]
except Exception:
    pass

# ---------------------------------------------------------------------------
# Defaults (Termux / Android paths)
# ---------------------------------------------------------------------------

DEFAULT_API = Path("/storage/emulated/0/Download/BunnyLoader-API")
DEFAULT_SOURCES = {
    "BunnyLoader-API": Path("/storage/emulated/0/Download/BunnyLoader-API"),
    "Magic Storage Original Source": Path(
        "/storage/emulated/0/Download/SteamWorkshop/Mods/Magic Storage/Source - 2025.7/"
    ),
    "Magic Storage Adaptation": Path(
        "/storage/emulated/0/Download/Magic storage adaptation/"
    ),
    "BunnyLoader ModSources": Path(
        "/storage/emulated/0/Android/data/com.bunnyloader.potatolabs/files/ModSources/"
    ),
}
DEFAULT_REPORT_DIR = Path("/storage/emulated/0/Download/BunnyLoader-Reports")
# Filename/path-based component candidates. Keep these patterns narrow:
# broad words such as "heart", "connector", "deposit" and "crafting" create
# false inclusions (e.g. MissingHeartPopup.cs and DecraftingGUI.cs).
CORE_COMPONENTS = {
    "heart": re.compile(
        r"(?:^|/)(?:TE)?StorageHeart\\.cs$", re.I
    ),
    "unit": re.compile(
        r"(?:^|/)(?:TE)?(?:Abstract|Creative)?StorageUnit(?:Tier(?:Loader)?)?\\.cs$"
        r"|(?:^|/)(?:BaseStorageUnitItem|StorageUnitItem)\\.cs$", re.I
    ),
    "upgrades": re.compile(
        r"(?:^|/)(?:BaseStorageUpgradeItem|StorageUnitTier(?:Loader)?)\\.cs$", re.I
    ),
    "connector": re.compile(
        r"(?:^|/)StorageConnector\\.cs$", re.I
    ),
    "access": re.compile(
        r"(?:^|/)(?:StorageAccess|CraftingAccess|PortableCraftingAccess(?:HM)?"
        r"|UIStorageControlDepositPlayerInventoryButton)\\.cs$", re.I
    ),
    "crafting": re.compile(
        r"(?:^|/)(?:TECraftingAccess|CraftingAccess|CraftingGUI"
        r"|StorageCraftingInterface)\\.cs$", re.I
    ),
}
CORE_EXCLUDE_PATHS = re.compile(
    r"(?:^|/)(?:Examples?|Security|CrossMod|Decrafting|Shimmer)(?:/|$)"
    r"|(?:^|/)Decrafting[^/]*\\.cs$"
    r"|(?:^|/)MissingHeartPopup\\.cs$",
    re.I,
)
CONFIG_PATH = Path.home() / ".bl_api_inspector.json"

CS_KEYWORDS = {
    "if", "for", "foreach", "while", "switch", "catch", "using", "lock",
    "return", "nameof", "typeof", "sizeof", "checked", "unchecked",
    "when", "throw", "base", "this", "new", "await", "yield", "var",
    "true", "false", "null", "void", "int", "string", "bool", "float",
    "double", "long", "short", "byte", "char", "object", "decimal",
}

# Method / call extraction (keeps original regex behaviour + improvements)
CALL_RE = re.compile(
    r"(?<![\w])(?:(?P<qual>(?:global::)?[A-Za-z_]\w*(?:(?:\.|::)[A-Za-z_]\w*)*)\s*\.\s*)?"
    r"(?P<name>[A-Za-z_]\w*)\s*<[^;{}()]*>\s*\(|"
    r"(?<![\w])(?:(?P<qual2>(?:global::)?[A-Za-z_]\w*(?:(?:\.|::)[A-Za-z_]\w*)*)\s*\.\s*)?"
    r"(?P<name2>[A-Za-z_]\w*)\s*\("
)

# Type / class-like references (simple heuristic)
TYPE_RE = re.compile(
    r"(?<![A-Za-z0-9_])(?:(?:global::)?[A-Za-z_]\w*(?:\.[A-Za-z_]\w*)*)"
    r"(?:\s*<[^;{}()]*>)?(?![A-Za-z0-9_])"
)

# ---------------------------------------------------------------------------
# Configuration
# ---------------------------------------------------------------------------

class Config:
    def __init__(self) -> None:
        self.api_dir: Path = DEFAULT_API
        self.source_dir: Optional[Path] = None
        self.report_dir: Path = DEFAULT_REPORT_DIR
        self.recursive: bool = True
        self.verbose: bool = True
        self.last_report: Optional[str] = None
        self._load()

    def _load(self) -> None:
        if not CONFIG_PATH.is_file():
            return
        try:
            data = json.loads(CONFIG_PATH.read_text(encoding="utf-8"))
            if "api_dir" in data:
                self.api_dir = Path(data["api_dir"])
            if "source_dir" in data and data["source_dir"]:
                self.source_dir = Path(data["source_dir"])
            if "report_dir" in data:
                self.report_dir = Path(data["report_dir"])
            if "recursive" in data:
                self.recursive = bool(data["recursive"])
            if "verbose" in data:
                self.verbose = bool(data["verbose"])
            if "last_report" in data:
                self.last_report = data["last_report"]
        except Exception as exc:
            print(f"[warn] Could not load config: {exc}")

    def save(self) -> None:
        data = {
            "api_dir": str(self.api_dir),
            "source_dir": str(self.source_dir) if self.source_dir else None,
            "report_dir": str(self.report_dir),
            "recursive": self.recursive,
            "verbose": self.verbose,
            "last_report": self.last_report,
        }
        try:
            CONFIG_PATH.parent.mkdir(parents=True, exist_ok=True)
            CONFIG_PATH.write_text(
                json.dumps(data, indent=2, ensure_ascii=False) + "\n",
                encoding="utf-8",
            )
        except Exception as exc:
            print(f"[warn] Could not save config: {exc}")


# ---------------------------------------------------------------------------
# Helpers
# ---------------------------------------------------------------------------

def clear_screen() -> None:
    # Works on Termux / most terminals; suppress noise when TERM is unset
    try:
        if os.name == "nt":
            os.system("cls")
        else:
            # Prefer ANSI when possible; fall back to clear
            sys.stdout.write("\033[2J\033[H")
            sys.stdout.flush()
    except Exception:
        pass


def pause(msg: str = "Press Enter to continue...") -> None:
    try:
        input(msg)
    except (EOFError, KeyboardInterrupt):
        print()


def safe_input(prompt: str = "") -> str:
    try:
        return input(prompt).strip()
    except (EOFError, KeyboardInterrupt):
        print()
        return ""


def read_text(path: Path) -> str:
    try:
        return path.read_text(encoding="utf-8", errors="replace")
    except Exception:
        return ""


def path_exists(p: Path) -> bool:
    try:
        return p.exists()
    except Exception:
        return False


def is_dir(p: Path) -> bool:
    try:
        return p.is_dir()
    except Exception:
        return False


def is_file(p: Path) -> bool:
    try:
        return p.is_file()
    except Exception:
        return False


# Directories we never need to descend into while scanning source/API trees
_SKIP_DIRS = {
    ".git", ".vs", ".idea", "bin", "obj", "packages", "node_modules",
    "__pycache__", ".svn", "TestResults", "packages",
}


def list_cs_files(root: Path, recursive: bool = True) -> List[Path]:
    """Collect .cs files. Uses os.walk for better progress on large Android trees."""
    files: List[Path] = []
    try:
        if not recursive:
            for p in root.glob("*.cs"):
                if p.is_file():
                    files.append(p)
            return sorted(files)

        count_dirs = 0
        for dirpath, dirnames, filenames in os.walk(str(root)):
            # Prune noisy / irrelevant folders in-place
            dirnames[:] = [d for d in dirnames if d not in _SKIP_DIRS and not d.startswith(".")]
            count_dirs += 1
            if count_dirs == 1 or count_dirs % 50 == 0:
                print(f"  Walking directories... ({count_dirs} dirs, {len(files)} .cs so far)", flush=True)
            for name in filenames:
                if name.endswith(".cs") or name.endswith(".CS"):
                    files.append(Path(dirpath) / name)
    except PermissionError:
        print(f"[error] Permission denied: {root}", flush=True)
    except Exception as exc:
        print(f"[error] Cannot list files in {root}: {exc}", flush=True)
    return sorted(files)


def select_component_files(source: Path, components: List[str], recursive: bool = True) -> List[Path]:
    """Select conservative filename/path candidates for the requested core components.

    This is a scope heuristic, not semantic C# dependency analysis. Excluded folders
    and decrafting/security/example files are intentionally kept out of the core scan.
    """
    patterns = [CORE_COMPONENTS[name] for name in components if name in CORE_COMPONENTS]
    candidates = list_cs_files(source, recursive=recursive)
    selected: List[Path] = []
    for path in candidates:
        try:
            label = path.relative_to(source).as_posix()
        except ValueError:
            label = path.as_posix()
        if CORE_EXCLUDE_PATHS.search(label):
            continue
        if any(pattern.search(label) for pattern in patterns):
            selected.append(path)
    return selected


def iter_api_files(root: Path):
    allowed = {".json", ".md", ".txt", ".cs"}
    try:
        for dirpath, dirnames, filenames in os.walk(str(root)):
            dirnames[:] = [d for d in dirnames if d not in _SKIP_DIRS and not d.startswith(".")]
            for name in filenames:
                path = Path(dirpath) / name
                try:
                    if path.suffix.lower() in allowed:
                        yield path
                except Exception:
                    continue
    except Exception as exc:
        print(f"[error] Cannot walk API directory: {exc}", flush=True)


# ---------------------------------------------------------------------------
# API Index (lazy, lightweight)
# ---------------------------------------------------------------------------

# Identifier token extractor used while building the inverted index
_IDENT_RE = re.compile(r"[A-Za-z_][A-Za-z0-9_]*")


class ApiIndex:
    """Line-oriented API docs index with an inverted identifier map.

    Building the inverted index once makes name lookups O(1) instead of
    re-scanning every documentation line for every source symbol.
    """

    def __init__(self, root: Path) -> None:
        self.root = root
        self.records: List[Tuple[str, int, str]] = []  # (rel, line_no, line)
        # name.casefold() -> list of record indices into self.records
        self._name_index: Dict[str, List[int]] = {}
        self._loaded = False
        self.file_count = 0

    def load(self, force: bool = False) -> None:
        if self._loaded and not force:
            return
        self.records.clear()
        self._name_index.clear()
        self.file_count = 0
        if not is_dir(self.root):
            print(f"[error] API directory not found: {self.root}")
            return

        print("  Indexing API documentation...", flush=True)
        t0 = time.time()
        seen_files = set()
        for path in iter_api_files(self.root):
            text = read_text(path)
            if not text:
                continue
            try:
                rel = str(path.relative_to(self.root))
            except ValueError:
                rel = str(path)
            seen_files.add(rel)
            for line_no, line in enumerate(text.splitlines(), 1):
                stripped = line.strip()
                if not stripped:
                    continue
                idx = len(self.records)
                self.records.append((rel, line_no, stripped))
                # Index every identifier on the line (case-insensitive key)
                for tok in _IDENT_RE.findall(stripped):
                    key = tok.casefold()
                    bucket = self._name_index.get(key)
                    if bucket is None:
                        self._name_index[key] = [idx]
                    else:
                        # Avoid duplicate index entries for the same line
                        if not bucket or bucket[-1] != idx:
                            bucket.append(idx)
        self.file_count = len(seen_files)
        self._loaded = True
        elapsed = time.time() - t0
        print(
            f"  Indexed {self.file_count} files, {len(self.records)} lines, "
            f"{len(self._name_index)} unique names ({elapsed:.1f}s)",
            flush=True,
        )

    def search(self, query: str, limit: int = 100) -> List[Tuple[str, int, str]]:
        """Substring search (still linear, but only used for interactive queries)."""
        self.load()
        q = query.casefold()
        hits: List[Tuple[str, int, str]] = []
        for rel, line_no, line in self.records:
            if q in line.casefold():
                hits.append((rel, line_no, line))
                if len(hits) >= limit:
                    break
        return hits

    def name_matches(self, name: str, limit: int = 20) -> List[Tuple[str, int, str]]:
        """Whole-identifier match via inverted index — O(hits), not O(all lines)."""
        self.load()
        indices = self._name_index.get(name.casefold(), [])
        hits: List[Tuple[str, int, str]] = []
        for idx in indices:
            if len(hits) >= limit:
                break
            hits.append(self.records[idx])
        return hits


# ---------------------------------------------------------------------------
# C# Source Extraction
# ---------------------------------------------------------------------------

def clean_csharp(text: str) -> str:
    """Strip comments and string/char literals to reduce false positives.

    Uses a single linear pass instead of multiple full-file regex scans
    so large source files stay responsive on Termux.
    """
    out: List[str] = []
    i = 0
    n = len(text)
    while i < n:
        c = text[i]
        # Line comment
        if c == "/" and i + 1 < n and text[i + 1] == "/":
            i += 2
            while i < n and text[i] != "\n":
                i += 1
            continue
        # Block comment
        if c == "/" and i + 1 < n and text[i + 1] == "*":
            i += 2
            while i + 1 < n and not (text[i] == "*" and text[i + 1] == "/"):
                # keep newlines so line numbers stay aligned
                if text[i] == "\n":
                    out.append("\n")
                i += 1
            i += 2 if i + 1 < n else 1
            continue
        # String literal
        if c == '"':
            out.append('""')
            i += 1
            while i < n:
                if text[i] == "\\":
                    i += 2
                    continue
                if text[i] == '"':
                    i += 1
                    break
                i += 1
            continue
        # Char literal
        if c == "'":
            out.append("''")
            i += 1
            while i < n:
                if text[i] == "\\":
                    i += 2
                    continue
                if text[i] == "'":
                    i += 1
                    break
                i += 1
            continue
        out.append(c)
        i += 1
    return "".join(out)


# Rough patterns that look like method / constructor *definitions*
_DEF_HINT = re.compile(
    r"(?:public|private|protected|internal|static|virtual|override|abstract|"
    r"sealed|partial|extern|unsafe|async|new)\s+",
    re.I,
)


def extract_calls_from_text(text: str) -> List[Tuple[int, str, str]]:
    """Return list of (line_no, qualifier, name) for call-like sites.

    Heuristic only: method *definitions* that contain access modifiers on the
    same line are skipped to reduce noise. This is still not a real parser.
    """
    cleaned = clean_csharp(text)
    lines = cleaned.splitlines()
    found: List[Tuple[int, str, str]] = []
    for match in CALL_RE.finditer(cleaned):
        name = match.group("name") or match.group("name2")
        qualifier = match.group("qual") or match.group("qual2") or ""
        if not name or name in CS_KEYWORDS:
            continue
        line_no = cleaned.count("\n", 0, match.start()) + 1
        # Skip likely definitions (access modifier appears before the match on the line)
        try:
            line = lines[line_no - 1]
            prefix = line[: line.find(name) if name in line else 0]
            if _DEF_HINT.search(prefix) and not qualifier:
                # e.g. "public override void OnEnterWorld(" → skip
                continue
        except Exception:
            pass
        found.append((line_no, qualifier, name))
    return found


def extract_usings(text: str) -> List[str]:
    usings = []
    for m in re.finditer(r"^\s*using\s+([^;]+);", text, re.M):
        usings.append(m.group(1).strip())
    return usings


# ---------------------------------------------------------------------------
# Audit engine
# ---------------------------------------------------------------------------

AuditResult = Dict[str, Any]


def audit_source(
    api: ApiIndex,
    source_root: Path,
    recursive: bool = True,
    limit_per_symbol: int = 5,
    files: Optional[List[Path]] = None,
) -> AuditResult:
    """Audit C# sources against the API index.

    If *files* is provided, only those paths are scanned (selective audit).
    Otherwise the whole *source_root* tree is scanned.
    """
    t0 = time.time()
    api.load()  # builds inverted index once

    if files is None:
        print("  Listing C# files...", flush=True)
        files = list_cs_files(source_root, recursive=recursive)
    else:
        # Keep only paths that still look readable
        files = [p for p in files if is_file(p)]

    print(f"  Found {len(files)} .cs file(s). Extracting symbols...", flush=True)

    all_calls: List[Tuple[Path, int, str, str]] = []
    for i, path in enumerate(files, 1):
        if i == 1 or i % 25 == 0 or i == len(files):
            print(f"  Scanning file {i}/{len(files)}...", flush=True)
        text = read_text(path)
        if not text:
            continue
        for line_no, qualifier, name in extract_calls_from_text(text):
            all_calls.append((path, line_no, qualifier, name))

    # Group by symbol, but retain every source call site for traceability.
    unique: Dict[Tuple[str, str], Dict[str, Any]] = {}
    for path, line_no, qualifier, name in all_calls:
        key = (qualifier.casefold(), name.casefold())
        entry = unique.get(key)
        if entry is None:
            entry = {
                "path": path,
                "line": line_no,
                "qualifier": qualifier,
                "name": name,
                "occurrences": [],
            }
            unique[key] = entry
        entry["occurrences"].append({"file": str(path), "line": line_no})

    print(f"  Matching {len(unique)} unique symbols against API index...", flush=True)
    findings: List[Dict[str, Any]] = []
    for entry in unique.values():
        path = entry["path"]
        line_no = entry["line"]
        qualifier = entry["qualifier"]
        name = entry["name"]
        evidence = api.name_matches(name, limit=limit_per_symbol)

        # Identifier presence is the only fact this lexical index can establish.
        # Signature / overload compatibility remains unverified either way.
        status = "FOUND_NAME" if evidence else "NOT_FOUND"

        findings.append({
            "status": status,
            "signature_status": "UNVERIFIED",
            "file": str(path),
            "line": line_no,
            "qualifier": qualifier,
            "name": name,
            "symbol": f"{qualifier}.{name}" if qualifier else name,
            "occurrence_count": len(entry["occurrences"]),
            "occurrences": entry["occurrences"],
            "evidence": [
                {"file": rel, "line": ln, "text": sn[:300]}
                for rel, ln, sn in evidence
            ],
        })

    findings.sort(key=lambda x: (x["status"], x["file"], x["line"], x["name"].lower()))

    counts = {"FOUND_NAME": 0, "NOT_FOUND": 0}
    for f in findings:
        counts[f["status"]] = counts.get(f["status"], 0) + 1

    elapsed = time.time() - t0
    print(f"  Audit finished in {elapsed:.1f}s", flush=True)

    return {
        "timestamp": datetime.now().isoformat(timespec="seconds"),
        "api_root": str(api.root),
        "source_root": str(source_root),
        "files_scanned": len(files),
        "calls_found": len(all_calls),
        "unique_symbols": len(findings),
        "counts": counts,
        "findings": findings,
        "limitation": (
            "FOUND_NAME only indicates that the identifier appears in the "
            "documentation; NOT_FOUND only means no name match was indexed. "
            "Neither status proves API ownership or incompatibility. Signature, "
            "overload, parameter types and runtime compatibility are UNVERIFIED. "
            "Every detected source call site is retained in each finding."
        ),
    }


# ---------------------------------------------------------------------------
# Report export
# ---------------------------------------------------------------------------

def _unique_report_path(directory: Path, stem: str, ext: str) -> Path:
    directory.mkdir(parents=True, exist_ok=True)
    candidate = directory / f"{stem}.{ext}"
    if not candidate.exists():
        return candidate
    n = 1
    while True:
        candidate = directory / f"{stem}_{n}.{ext}"
        if not candidate.exists():
            return candidate
        n += 1


def export_report(report: AuditResult, fmt: str, out_dir: Path) -> Path:
    ts = datetime.now().strftime("%Y%m%d_%H%M%S")
    stem = f"bunnyloader_audit_{ts}"

    if fmt == "json":
        path = _unique_report_path(out_dir, stem, "json")
        path.write_text(
            json.dumps(report, indent=2, ensure_ascii=False) + "\n",
            encoding="utf-8",
        )
        return path

    if fmt == "md":
        path = _unique_report_path(out_dir, stem, "md")
        lines = [
            "# BunnyLoader API Audit Report",
            "",
            f"- **Scan time**: {report['timestamp']}",
            f"- **API folder**: `{report['api_root']}`",
            f"- **Source folder**: `{report['source_root']}`",
            f"- **Component scope**: {', '.join(report.get('scope', [])) or 'ALL SOURCE'}",
            f"- **Files scanned**: {report['files_scanned']}",
            f"- **Call sites found**: {report['calls_found']}",
            f"- **Unique symbols**: {report['unique_symbols']}",
            "",
            "## Summary",
            "",
            f"| Status | Count |",
            f"|--------|------:|",
        ]
        for k in ("FOUND_NAME", "NEEDS_REVIEW", "NOT_FOUND"):
            lines.append(f"| {k} | {report['counts'].get(k, 0)} |")
        lines.extend([
            "",
            f"> {report['limitation']}",
            "",
            "## Detailed Findings",
            "",
        ])
        for f in report["findings"]:
            lines.append(f"### `{f['symbol']}` — **{f['status']}**")
            lines.append(f"- Source: `{f['file']}:{f['line']}`")
            if f["evidence"]:
                lines.append("- Documentation hits:")
                for ev in f["evidence"]:
                    lines.append(f"  - `{ev['file']}:{ev['line']}` — `{ev['text']}`")
            lines.append("")
        path.write_text("\n".join(lines) + "\n", encoding="utf-8")
        return path

    # plain text
    path = _unique_report_path(out_dir, stem, "txt")
    lines = [
        "BunnyLoader API Audit Report",
        "=" * 40,
        f"Scan time     : {report['timestamp']}",
        f"API folder    : {report['api_root']}",
        f"Source folder : {report['source_root']}",
        f"Component scope: {', '.join(report.get('scope', [])) or 'ALL SOURCE'}",
        f"Files scanned : {report['files_scanned']}",
        f"Call sites    : {report['calls_found']}",
        f"Unique symbols: {report['unique_symbols']}",
        "",
        "Summary:",
    ]
    for k in ("FOUND_NAME", "NEEDS_REVIEW", "NOT_FOUND"):
        lines.append(f"  {k}: {report['counts'].get(k, 0)}")
    lines.extend(["", report["limitation"], "", "Detailed findings:", ""])
    for f in report["findings"]:
        lines.append(f"[{f['status']}] {f['symbol']}")
        lines.append(f"  Source: {f['file']}:{f['line']}")
        for ev in f["evidence"]:
            lines.append(f"  API:    {ev['file']}:{ev['line']}: {ev['text']}")
        lines.append("")
    path.write_text("\n".join(lines) + "\n", encoding="utf-8")
    return path


# ---------------------------------------------------------------------------
# Interactive UI helpers
# ---------------------------------------------------------------------------

def print_header(title: str) -> None:
    print("=" * 40)
    print(f"  {title}")
    print("=" * 40)
    print()


def select_from_list(items: List[str], prompt: str = "Select: ") -> Optional[int]:
    """Return 0-based index or None for cancel / invalid."""
    if not items:
        print("(empty list)")
        return None
    for i, item in enumerate(items, 1):
        print(f"[{i}] {item}")
    print("[0] Back / Cancel")
    print()
    raw = safe_input(prompt)
    if not raw:
        return None
    try:
        n = int(raw)
    except ValueError:
        print("Invalid number.")
        return None
    if n == 0:
        return None
    if 1 <= n <= len(items):
        return n - 1
    print("Out of range.")
    return None


def select_folder(cfg: Config, title: str = "SELECT TARGET FOLDER") -> Optional[Path]:
    print_header(title)
    options = list(DEFAULT_SOURCES.keys()) + ["Custom Folder Path"]
    # Show existence status
    display = []
    for name in DEFAULT_SOURCES:
        p = DEFAULT_SOURCES[name]
        mark = "OK" if is_dir(p) else "MISSING"
        display.append(f"{name}  [{mark}]")
    display.append("Custom Folder Path")

    idx = select_from_list(display, "Select target: ")
    if idx is None:
        return None

    if idx < len(DEFAULT_SOURCES):
        name = list(DEFAULT_SOURCES.keys())[idx]
        path = DEFAULT_SOURCES[name]
        if not is_dir(path):
            print(f"[warn] Directory does not exist: {path}")
            cont = safe_input("Use it anyway? [y/N]: ").lower()
            if cont != "y":
                return None
        return path

    # Custom
    raw = safe_input("Enter full folder path: ")
    if not raw:
        return None
    path = Path(raw).expanduser()
    if not is_dir(path):
        print(f"[error] Directory not found: {path}")
        return None
    return path


def select_cs_file(source_root: Optional[Path]) -> Optional[Path]:
    print_header("SELECT C# FILE")
    print("[1] Enter custom file path")
    if source_root and is_dir(source_root):
        print("[2] Choose from source folder")
    print("[0] Back")
    print()
    choice = safe_input("Select: ")
    if choice == "0" or not choice:
        return None
    if choice == "1":
        raw = safe_input("Full path to .cs file: ")
        if not raw:
            return None
        p = Path(raw).expanduser()
        if not is_file(p):
            print(f"[error] File not found: {p}")
            return None
        if p.suffix.lower() != ".cs":
            print("[warn] File does not end with .cs")
        return p
    if choice == "2" and source_root and is_dir(source_root):
        files = list_cs_files(source_root, recursive=True)
        if not files:
            print("No .cs files found.")
            return None
        # Show relative paths for readability
        display = []
        for f in files:
            try:
                display.append(str(f.relative_to(source_root)))
            except ValueError:
                display.append(str(f))
        # Paginate if many
        page_size = 30
        page = 0
        while True:
            start = page * page_size
            chunk = display[start:start + page_size]
            if not chunk:
                print("No more files.")
                return None
            print(f"\n--- Files {start + 1}-{start + len(chunk)} of {len(display)} ---")
            for i, name in enumerate(chunk, 1):
                print(f"[{i}] {name}")
            print("[n] Next page  [p] Previous  [0] Cancel")
            raw = safe_input("Select file number: ")
            if raw == "0" or not raw:
                return None
            if raw.lower() == "n":
                if start + page_size < len(display):
                    page += 1
                continue
            if raw.lower() == "p":
                if page > 0:
                    page -= 1
                continue
            try:
                n = int(raw)
            except ValueError:
                print("Invalid.")
                continue
            if 1 <= n <= len(chunk):
                return files[start + n - 1]
            print("Out of range.")
    print("Invalid choice.")
    return None


# ---------------------------------------------------------------------------
# Menu actions
# ---------------------------------------------------------------------------

def action_search(cfg: Config, api: ApiIndex) -> None:
    print_header("SEARCH API DOCUMENTATION")
    if not is_dir(cfg.api_dir):
        print(f"[error] API directory not found: {cfg.api_dir}")
        print("Change it in Settings (option 8).")
        pause()
        return
    query = safe_input("Search query: ")
    if not query:
        return
    limit_raw = safe_input("Max results [100]: ") or "100"
    try:
        limit = max(1, int(limit_raw))
    except ValueError:
        limit = 100

    print(f"\nSearching for '{query}' ...")
    hits = api.search(query, limit=limit)
    if not hits:
        print("No matches.")
    else:
        print(f"Found {len(hits)} match(es):\n")
        for rel, line_no, line in hits:
            print(f"  {rel}:{line_no}")
            print(f"    {line[:200]}")
            print()
    print(
        "Note: A name match does NOT prove API compatibility "
        "(signature / overload / types)."
    )
    pause()


def _parse_file_selection(raw: str, total: int) -> Optional[List[int]]:
    """Parse inputs like '1 2 3', '1,2,3', '1-4', 'all'.

    Returns 0-based indices, or None on cancel/invalid.
    """
    raw = raw.strip().lower()
    if not raw or raw in {"0", "q", "cancel", "back"}:
        return None
    if raw in {"all", "*"}:
        return list(range(total))

    selected: set = set()
    # Split on comma or whitespace
    tokens = re.split(r"[,\s]+", raw)
    for tok in tokens:
        if not tok:
            continue
        if "-" in tok:
            parts = tok.split("-", 1)
            try:
                a, b = int(parts[0]), int(parts[1])
            except ValueError:
                print(f"[warn] Invalid range: {tok}")
                continue
            if a > b:
                a, b = b, a
            for n in range(a, b + 1):
                if 1 <= n <= total:
                    selected.add(n - 1)
                else:
                    print(f"[warn] Out of range: {n}")
        else:
            try:
                n = int(tok)
            except ValueError:
                print(f"[warn] Invalid number: {tok}")
                continue
            if 1 <= n <= total:
                selected.add(n - 1)
            else:
                print(f"[warn] Out of range: {n}")
    if not selected:
        return None
    return sorted(selected)


def _pick_cs_files_for_audit(source: Path, recursive: bool) -> Optional[List[Path]]:
    """List .cs files and let the user pick some (or all)."""
    print("  Listing files...", flush=True)
    files = list_cs_files(source, recursive=recursive)
    if not files:
        print("No .cs files found in that folder.")
        return None

    print(f"\nFound {len(files)} .cs file(s):\n")
    page_size = 40
    page = 0
    while True:
        start = page * page_size
        chunk = files[start:start + page_size]
        if not chunk and page > 0:
            page = max(0, page - 1)
            continue

        for i, f in enumerate(chunk, start + 1):
            try:
                rel = f.relative_to(source)
            except ValueError:
                rel = f
            print(f"  [{i}] {rel}")

        end = start + len(chunk)
        print()
        print(f"Showing {start + 1}-{end} of {len(files)}")
        print("Select files: e.g.  1 2 3 4   or  1-4   or  all")
        if end < len(files):
            print("             n = next page")
        if page > 0:
            print("             p = previous page")
        print("             0 = cancel")
        raw = safe_input("Your choice: ")

        if raw.lower() == "n" and end < len(files):
            page += 1
            continue
        if raw.lower() == "p" and page > 0:
            page -= 1
            continue

        indices = _parse_file_selection(raw, len(files))
        if indices is None:
            print("Cancelled.")
            return None
        chosen = [files[i] for i in indices]
        print(f"\nSelected {len(chosen)} file(s).")
        return chosen


def action_audit(cfg: Config, api: ApiIndex) -> None:
    print_header("AUDIT C# SOURCE")
    if not is_dir(cfg.api_dir):
        print(f"[error] API directory not found: {cfg.api_dir}")
        pause()
        return

    source = cfg.source_dir
    if source is None or not is_dir(source):
        print("No valid source folder set. Please select one.")
        source = select_folder(cfg)
        if source is None:
            return
        cfg.source_dir = source
        cfg.save()

    print(f"API   : {cfg.api_dir}")
    print(f"Source: {source}")
    print(f"Recursive: {cfg.recursive}")
    print()
    print("[1] Audit ALL .cs files in folder")
    print("[2] Pick specific files (e.g. 1 2 3 4)")
    print("[0] Back")
    mode = safe_input("Select: ")
    if mode == "0" or not mode:
        return

    selected_files: Optional[List[Path]] = None
    if mode == "2":
        selected_files = _pick_cs_files_for_audit(source, cfg.recursive)
        if not selected_files:
            pause()
            return
    elif mode != "1":
        print("Invalid choice.")
        pause()
        return

    confirm = safe_input("Start audit? [Y/n]: ").lower()
    if confirm == "n":
        return

    print("\nStarting audit...", flush=True)
    print("(Progress appears below. API index is built once on first use.)\n", flush=True)
    try:
        sys.stdout.flush()
    except Exception:
        pass

    report = audit_source(
        api,
        source,
        recursive=cfg.recursive,
        files=selected_files,
    )

    print(f"\nFiles scanned   : {report['files_scanned']}")
    print(f"Call sites found: {report['calls_found']}")
    print(f"Unique symbols  : {report['unique_symbols']}")
    print("\nSummary:")
    for k, v in report["counts"].items():
        print(f"  {k}: {v}")
    print()
    print(report["limitation"])
    print()

    # Show a sample of findings
    show_limit = 40 if cfg.verbose else 15
    for i, f in enumerate(report["findings"]):
        if i >= show_limit:
            remaining = len(report["findings"]) - show_limit
            print(f"... and {remaining} more. Export a report for full details.")
            break
        print(f"[{f['status']}] {f['symbol']}")
        print(f"  Source: {f['file']}:{f['line']}")
        if cfg.verbose:
            for ev in f["evidence"][:2]:
                print(f"  API:    {ev['file']}:{ev['line']}: {ev['text'][:120]}")
        print()

    # Offer export
    save = safe_input("Export report now? [y/N]: ").lower()
    if save == "y":
        _do_export(cfg, report)
    else:
        # Keep in memory for later export via menu
        cfg._last_audit = report  # type: ignore[attr-defined]
    pause()


def action_core_audit(cfg: Config, api: ApiIndex) -> None:
    """Run a focused audit for the core Magic Storage components."""
    print_header("CORE COMPONENTS AUDIT")
    source = cfg.source_dir
    if source is None or not is_dir(source):
        source = select_folder(cfg, "SELECT MAGIC STORAGE SOURCE")
        if source is None:
            return
        cfg.source_dir = source
        cfg.save()

    labels = [
        "Storage Heart",
        "Storage Unit",
        "Storage Unit Upgrades",
        "Storage Connector",
        "Storage Access",
        "Storage Crafting Interface",
    ]
    keys = list(CORE_COMPONENTS)
    print("Select one or more components (e.g. 1 2 3, or all):")
    for i, label in enumerate(labels, 1):
        print(f"[{i}] {label}")
    print("[0] Back")
    raw = safe_input("Components: ").strip().lower()
    if raw in {"", "0", "q", "back"}:
        return
    if raw == "all":
        chosen = keys
    else:
        indices = _parse_file_selection(raw, len(keys))
        if not indices:
            print("No components selected.")
            pause()
            return
        chosen = [keys[i] for i in indices]

    files = select_component_files(source, chosen, recursive=cfg.recursive)
    print(f"\nMatched {len(files)} candidate .cs file(s):")
    for path in files:
        try:
            print(f"  - {path.relative_to(source)}")
        except ValueError:
            print(f"  - {path}")
    if not files:
        print("No filenames matched these component patterns.")
        print("Use the normal audit's manual file picker for unusual filenames.")
        pause()
        return
    if safe_input("\nStart focused audit? [Y/n]: ").lower() == "n":
        return

    report = audit_source(api, source, recursive=cfg.recursive, files=files)
    report["scope"] = chosen
    out = export_report(report, "txt", cfg.report_dir)
    cfg.last_report = str(out)
    cfg.save()
    cfg._last_audit = report  # type: ignore[attr-defined]
    print(f"\nAudit complete. TXT report saved:\n{out}")
    print(f"Files: {report['files_scanned']} | Call sites: {report['calls_found']} | Symbols: {report['unique_symbols']}")
    print("Reminder: conservative filename/path filtering is used; this is not semantic dependency analysis.")
    pause()


def action_inspect_file(cfg: Config, api: ApiIndex) -> None:
    print_header("INSPECT SINGLE C# FILE")
    path = select_cs_file(cfg.source_dir)
    if path is None:
        return
    text = read_text(path)
    if not text:
        print("[error] Could not read file or file is empty.")
        pause()
        return

    calls = extract_calls_from_text(text)
    usings = extract_usings(text)

    print(f"\nFile: {path}")
    print(f"Usings ({len(usings)}):")
    for u in usings[:20]:
        print(f"  using {u};")
    if len(usings) > 20:
        print(f"  ... +{len(usings) - 20} more")
    print()

    if not calls:
        print("No method-call patterns detected.")
        pause()
        return

    # Unique by name
    seen = set()
    unique_calls = []
    for line_no, qual, name in calls:
        key = (qual.casefold(), name.casefold())
        if key not in seen:
            seen.add(key)
            unique_calls.append((line_no, qual, name))

    print(f"Detected call-like symbols: {len(unique_calls)}\n")
    for line_no, qual, name in unique_calls:
        symbol = f"{qual}.{name}" if qual else name
        evidence = api.name_matches(name, limit=3)
        if evidence:
            status = "FOUND_NAME / NEEDS_REVIEW"
        else:
            status = "NOT_FOUND"
        print(f"[{status}] {symbol}  (line {line_no})")
        for rel, ln, sn in evidence:
            print(f"    {rel}:{ln}: {sn[:160]}")
        print()
    print(
        "Reminder: name presence ≠ signature / overload compatibility."
    )
    pause()


def action_api_detail(cfg: Config, api: ApiIndex) -> None:
    print_header("INSPECT API CLASS / METHOD")
    if not is_dir(cfg.api_dir):
        print(f"[error] API directory not found: {cfg.api_dir}")
        pause()
        return
    query = safe_input("Symbol (e.g. WorldItem, Item.NewItem, TagCompound): ")
    if not query:
        return

    # Prefer whole-word style search first
    hits = api.name_matches(query.split(".")[-1], limit=50)
    # Also run substring search if few results
    if len(hits) < 5:
        extra = api.search(query, limit=50)
        # Merge unique
        seen = {(r, l) for r, l, _ in hits}
        for r, l, s in extra:
            if (r, l) not in seen:
                hits.append((r, l, s))

    if not hits:
        print("No matches found in the API documentation.")
        pause()
        return

    print(f"\nMatches for '{query}' ({len(hits)} shown):\n")
    for rel, line_no, line in hits:
        print(f"  {rel}:{line_no}")
        print(f"    {line[:220]}")
        print()
    print(
        "If signatures appear above, compare them manually with your source."
    )
    pause()


def action_browse_folders(cfg: Config) -> None:
    print_header("BROWSE / SET TARGET FOLDERS")
    print(f"Current API dir   : {cfg.api_dir}")
    print(f"  exists? {is_dir(cfg.api_dir)}")
    print(f"Current source dir: {cfg.source_dir or '(not set)'}")
    if cfg.source_dir:
        print(f"  exists? {is_dir(cfg.source_dir)}")
    print()
    print("[1] Change API documentation folder")
    print("[2] Change source / audit folder")
    print("[3] Quick-select source from presets")
    print("[0] Back")
    print()
    choice = safe_input("Select: ")
    if choice == "1":
        raw = safe_input(f"New API path [{cfg.api_dir}]: ")
        if raw:
            p = Path(raw).expanduser()
            if is_dir(p):
                cfg.api_dir = p
                cfg.save()
                print("API directory updated.")
            else:
                print(f"[error] Not a directory: {p}")
    elif choice == "2":
        raw = safe_input("New source path: ")
        if raw:
            p = Path(raw).expanduser()
            if is_dir(p):
                cfg.source_dir = p
                cfg.save()
                print("Source directory updated.")
            else:
                print(f"[error] Not a directory: {p}")
    elif choice == "3":
        p = select_folder(cfg)
        if p is not None:
            cfg.source_dir = p
            cfg.save()
            print(f"Source set to: {p}")
    pause()


def action_view_reports(cfg: Config) -> None:
    print_header("VIEW PREVIOUS REPORTS")
    if not is_dir(cfg.report_dir):
        print(f"Report directory does not exist yet: {cfg.report_dir}")
        pause()
        return
    files = sorted(
        [p for p in cfg.report_dir.iterdir()
         if p.is_file() and p.suffix.lower() in {".md", ".json", ".txt"}],
        key=lambda p: p.stat().st_mtime,
        reverse=True,
    )
    if not files:
        print("No reports found.")
        pause()
        return
    display = [f"{p.name}  ({p.stat().st_size} bytes)" for p in files[:40]]
    idx = select_from_list(display, "Open report: ")
    if idx is None:
        return
    path = files[idx]
    text = read_text(path)
    # Show first ~80 lines
    lines = text.splitlines()
    for line in lines[:80]:
        print(line)
    if len(lines) > 80:
        print(f"\n... ({len(lines) - 80} more lines) ...")
        print(f"Full path: {path}")
    pause()


def _do_export(cfg: Config, report: AuditResult) -> None:
    print("\nExport format:")
    print("[1] Markdown (.md)")
    print("[2] JSON (.json)")
    print("[3] Text (.txt)")
    print("[0] Cancel")
    choice = safe_input("Select: ")
    fmt_map = {"1": "md", "2": "json", "3": "txt"}
    fmt = fmt_map.get(choice)
    if not fmt:
        return
    try:
        path = export_report(report, fmt, cfg.report_dir)
        cfg.last_report = str(path)
        cfg.save()
        print(f"\nReport written to:\n  {path}")
    except Exception as exc:
        print(f"[error] Export failed: {exc}")


def action_export(cfg: Config) -> None:
    print_header("EXPORT AUDIT REPORT")
    report = getattr(cfg, "_last_audit", None)
    if report is None:
        print("No audit results in memory.")
        print("Run an audit first (option 2), then export.")
        # Offer to load last file?
        if cfg.last_report and is_file(Path(cfg.last_report)):
            print(f"\nLast exported report: {cfg.last_report}")
        pause()
        return
    _do_export(cfg, report)
    pause()


def action_settings(cfg: Config) -> None:
    while True:
        print_header("SETTINGS")
        print(f"[1] API documentation directory")
        print(f"    → {cfg.api_dir}")
        print(f"[2] Default source directory")
        print(f"    → {cfg.source_dir or '(not set)'}")
        print(f"[3] Report output directory")
        print(f"    → {cfg.report_dir}")
        print(f"[4] Recursive scanning         [{'ON' if cfg.recursive else 'OFF'}]")
        print(f"[5] Verbose results            [{'ON' if cfg.verbose else 'OFF'}]")
        print("[0] Back")
        print()
        choice = safe_input("Select: ")
        if choice == "0" or not choice:
            cfg.save()
            return
        if choice == "1":
            raw = safe_input("New API path: ")
            if raw:
                p = Path(raw).expanduser()
                cfg.api_dir = p
                print("Updated (existence will be checked on next use).")
        elif choice == "2":
            raw = safe_input("New source path (empty to clear): ")
            if raw == "":
                cfg.source_dir = None
            else:
                cfg.source_dir = Path(raw).expanduser()
            print("Updated.")
        elif choice == "3":
            raw = safe_input("New report directory: ")
            if raw:
                cfg.report_dir = Path(raw).expanduser()
                print("Updated.")
        elif choice == "4":
            cfg.recursive = not cfg.recursive
            print(f"Recursive = {cfg.recursive}")
        elif choice == "5":
            cfg.verbose = not cfg.verbose
            print(f"Verbose = {cfg.verbose}")
        else:
            print("Invalid.")
        print()


# ---------------------------------------------------------------------------
# Main interactive loop
# ---------------------------------------------------------------------------

def interactive_main() -> None:
    cfg = Config()
    api = ApiIndex(cfg.api_dir)

    while True:
        # Keep API index in sync if user changed the path
        if api.root != cfg.api_dir:
            api = ApiIndex(cfg.api_dir)

        clear_screen()
        print("=" * 40)
        print("       BUNNYLOADER API INSPECTOR")
        print("=" * 40)
        print()
        print("[1] Search API Documentation")
        print("[2] Audit C# Source Folder")
        print("[3] Inspect Single C# File")
        print("[4] Inspect API Class / Method")
        print("[5] Browse Target Folders")
        print("[6] View Previous Reports")
        print("[7] Export Audit Report")
        print("[8] Settings")
        print("[9] Core Components Audit (Magic Storage)")
        print("[0] Exit")
        print()
        print(f"API : {cfg.api_dir}")
        src_display = str(cfg.source_dir) if cfg.source_dir else "(not set)"
        print(f"SRC : {src_display}")
        print()

        choice = safe_input("Select option: ")
        if choice == "0":
            print("Bye.")
            cfg.save()
            break
        elif choice == "1":
            action_search(cfg, api)
        elif choice == "2":
            action_audit(cfg, api)
        elif choice == "3":
            action_inspect_file(cfg, api)
        elif choice == "4":
            action_api_detail(cfg, api)
        elif choice == "5":
            action_browse_folders(cfg)
        elif choice == "6":
            action_view_reports(cfg)
        elif choice == "7":
            action_export(cfg)
        elif choice == "8":
            action_settings(cfg)
        elif choice == "9":
            action_core_audit(cfg, api)
        else:
            print("Invalid selection. Enter a number from the menu.")
            pause()


# ---------------------------------------------------------------------------
# CLI compatibility (original search / audit subcommands)
# ---------------------------------------------------------------------------

def cli_main(argv: Optional[List[str]] = None) -> None:
    parser = argparse.ArgumentParser(
        description=(
            "BunnyLoader API Inspector – interactive or classic CLI mode."
        )
    )
    parser.add_argument(
        "--api",
        type=Path,
        default=None,
        help="BunnyLoader-API directory (overrides config)",
    )
    sub = parser.add_subparsers(dest="command")

    p_search = sub.add_parser("search", help="Search API documentation")
    p_search.add_argument("query")
    p_search.add_argument("--limit", type=int, default=100)

    p_audit = sub.add_parser("audit", help="Audit C# source against API docs")
    p_audit.add_argument("source", type=Path, help="Folder containing .cs files")
    p_audit.add_argument("--limit", type=int, default=250)
    p_audit.add_argument(
        "--component", action="append",
        choices=[*CORE_COMPONENTS.keys(), "all"],
        help="Limit scan to core component filename patterns; repeat to select multiple",
    )
    p_audit.add_argument(
        "--report-format", choices=["txt", "md", "json"], default="txt",
        help="Automatically export the full report (default: txt)",
    )
    p_audit.add_argument(
        "--report-dir", type=Path, default=None,
        help="Report output folder (default: configured report directory)",
    )

    args = parser.parse_args(argv)

    cfg = Config()
    if args.api is not None:
        cfg.api_dir = args.api

    if not args.command:
        # No subcommand → interactive mode
        interactive_main()
        return

    if not is_dir(cfg.api_dir):
        print(f"ERROR: API directory not found: {cfg.api_dir}", file=sys.stderr)
        print("Pass the correct folder using --api or set it in the interactive menu.",
              file=sys.stderr)
        sys.exit(2)

    api = ApiIndex(cfg.api_dir)

    if args.command == "search":
        hits = api.search(args.query, args.limit)
        print(f"Matches for: {args.query}\n")
        for rel, line_no, line in hits:
            print(f"{rel}:{line_no}: {line}")
        print(f"\nTotal displayed: {len(hits)}")
        print(
            "\nNote: name match does not prove signature/overload compatibility."
        )
    elif args.command == "audit":
        if not is_dir(args.source):
            print(f"ERROR: source directory not found: {args.source}",
                  file=sys.stderr)
            sys.exit(2)
        selected_files = None
        if args.component:
            chosen = list(CORE_COMPONENTS) if "all" in args.component else args.component
            selected_files = select_component_files(args.source, chosen, recursive=True)
            print("Component scope:", ", ".join(chosen))
            print(f"Matched candidate files: {len(selected_files)}")
            for path in selected_files:
                try:
                    print("  -", path.relative_to(args.source))
                except ValueError:
                    print("  -", path)
            if not selected_files:
                print("ERROR: no source files matched the selected component patterns.", file=sys.stderr)
                sys.exit(2)
        report = audit_source(api, args.source, recursive=True, files=selected_files)
        if args.component:
            report["scope"] = chosen
        print(f"\nAPI files indexed : {api.file_count} documentation files")
        print(f"Source calls found: {report['calls_found']}")
        print(f"Unique call names : {report['unique_symbols']}\n")

        show = report["findings"][: args.limit]
        for f in show:
            print(f"[{f['status']}] {f['symbol']}")
            print(f"  Source: {f['file']}:{f['line']}")
            for ev in f["evidence"][:3]:
                print(f"  API:    {ev['file']}:{ev['line']}: {ev['text'][:220]}")
            print()
        if len(report["findings"]) > args.limit:
            print(f"... {len(report['findings']) - args.limit} more symbols omitted.")
        print("Summary:")
        for k, v in sorted(report["counts"].items()):
            print(f"  {k}: {v}")
        print("\nIMPORTANT:", report["limitation"])
        report_dir = args.report_dir or cfg.report_dir
        report_path = export_report(report, args.report_format, report_dir)
        print(f"\nFull report saved: {report_path}")


if __name__ == "__main__":
    cli_main()
