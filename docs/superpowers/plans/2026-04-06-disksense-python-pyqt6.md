# DiskSense Pro — Python/PyQt6 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Réécrire DiskSense Pro en Python/PyQt6, cross-platform, lançable avec `python main.py` depuis le dossier `disksense/`.

**Architecture:** Core Python pur (scanner, duplicate_detector, exporter) séparé de l'UI PyQt6. Le scan tourne dans un `QThread` avec signaux de progression. Les panels sont des widgets indépendants alimentés par un `ScanResult`.

**Tech Stack:** Python 3.10+, PyQt6 ≥ 6.6, stdlib uniquement (csv, json, hashlib, logging, threading)

---

## Structure des fichiers

```
disksense/
├── main.py
├── requirements.txt
├── pytest.ini
├── core/
│   ├── __init__.py
│   ├── models.py            # Dataclasses partagés
│   ├── scanner.py           # Scan récursif + stats
│   ├── duplicate_detector.py# Hash MD5 → groupes de doublons
│   └── exporter.py          # Export CSV / JSON
├── ui/
│   ├── __init__.py
│   ├── main_window.py       # Fenêtre principale
│   ├── scan_worker.py       # QThread wrapper
│   ├── themes.py            # QSS Dark / Light
│   ├── utils.py             # format_size()
│   └── panels/
│       ├── __init__.py
│       ├── tree_panel.py
│       ├── filelist_panel.py
│       ├── extension_panel.py
│       ├── duplicates_panel.py
│       ├── errors_panel.py
│       └── details_panel.py
├── i18n/
│   ├── __init__.py
│   ├── fr.py
│   └── en.py
└── tests/
    ├── __init__.py
    ├── test_scanner.py
    ├── test_duplicate_detector.py
    └── test_exporter.py
```

---

### Task 1: Scaffold

**Files:**
- Create: `disksense/requirements.txt`
- Create: `disksense/pytest.ini`
- Create: `disksense/main.py`
- Create: tous les `__init__.py`

- [ ] **Step 1: Créer la structure de dossiers**

```bash
mkdir -p disksense/core disksense/ui/panels disksense/i18n disksense/tests
touch disksense/core/__init__.py disksense/ui/__init__.py disksense/ui/panels/__init__.py disksense/i18n/__init__.py disksense/tests/__init__.py
```

- [ ] **Step 2: Créer `disksense/requirements.txt`**

```
PyQt6>=6.6.0
pytest>=7.0.0
```

- [ ] **Step 3: Créer `disksense/pytest.ini`**

```ini
[pytest]
testpaths = tests
pythonpath = .
```

- [ ] **Step 4: Créer `disksense/main.py`**

```python
import sys
import os

# Make sure imports work when run from any directory
sys.path.insert(0, os.path.dirname(__file__))

from PyQt6.QtWidgets import QApplication
from ui.main_window import MainWindow


def main():
    app = QApplication(sys.argv)
    app.setApplicationName("DiskSense Pro")
    window = MainWindow()
    window.show()
    sys.exit(app.exec())


if __name__ == '__main__':
    main()
```

- [ ] **Step 5: Commit**

```bash
git add disksense/
git commit -m "feat(disksense): scaffold Python/PyQt6"
```

---

### Task 2: Data Models

**Files:**
- Create: `disksense/core/models.py`

- [ ] **Step 1: Créer `disksense/core/models.py`**

```python
from __future__ import annotations
from dataclasses import dataclass, field
from pathlib import Path


@dataclass
class ScanNode:
    path: Path
    name: str
    is_dir: bool
    logical_size: int = 0
    allocated_size: int = 0
    modified: float = 0.0
    children: list[ScanNode] = field(default_factory=list)


@dataclass
class FileEntry:
    path: Path
    name: str
    logical_size: int
    allocated_size: int
    modified: float


@dataclass
class ExtensionStat:
    extension: str
    count: int
    total_size: int
    percentage: float = 0.0


@dataclass
class DuplicateGroup:
    file_hash: str
    file_size: int
    files: list[Path] = field(default_factory=list)

    @property
    def wasted_space(self) -> int:
        return self.file_size * (len(self.files) - 1)


@dataclass
class ScanProgress:
    files_scanned: int = 0
    dirs_scanned: int = 0
    bytes_scanned: int = 0
    current_path: str = ''
    is_hashing: bool = False


@dataclass
class ScanResult:
    root_node: ScanNode
    top_files: list[FileEntry]
    extension_stats: list[ExtensionStat]
    duplicate_groups: list[DuplicateGroup]
    errors: list[str]
    total_files: int
    total_dirs: int
    total_size: int
    duration: float
```

- [ ] **Step 2: Commit**

```bash
git add disksense/core/models.py
git commit -m "feat(disksense): data models"
```

---

### Task 3: Scanner (TDD)

**Files:**
- Create: `disksense/tests/test_scanner.py`
- Create: `disksense/core/scanner.py`

- [ ] **Step 1: Écrire `disksense/tests/test_scanner.py`**

```python
import threading
from pathlib import Path
import pytest
from core.scanner import scan
from core.models import ScanResult


@pytest.fixture
def sample_tree(tmp_path):
    """
    tmp_path/
      dir_a/
        file1.txt  (100 bytes)
        file2.mp4  (500 bytes)
      dir_b/
        file3.txt  (200 bytes)
      root_file.txt (50 bytes)
    """
    (tmp_path / 'dir_a').mkdir()
    (tmp_path / 'dir_b').mkdir()
    (tmp_path / 'dir_a' / 'file1.txt').write_bytes(b'x' * 100)
    (tmp_path / 'dir_a' / 'file2.mp4').write_bytes(b'x' * 500)
    (tmp_path / 'dir_b' / 'file3.txt').write_bytes(b'x' * 200)
    (tmp_path / 'root_file.txt').write_bytes(b'x' * 50)
    return tmp_path


def test_scan_returns_result(sample_tree):
    result = scan(str(sample_tree))
    assert isinstance(result, ScanResult)


def test_scan_counts_files(sample_tree):
    result = scan(str(sample_tree))
    assert result.total_files == 4


def test_scan_counts_dirs(sample_tree):
    result = scan(str(sample_tree))
    assert result.total_dirs == 2


def test_scan_total_size(sample_tree):
    result = scan(str(sample_tree))
    assert result.total_size == 850


def test_scan_top_files_sorted_by_size(sample_tree):
    result = scan(str(sample_tree))
    sizes = [f.logical_size for f in result.top_files]
    assert sizes == sorted(sizes, reverse=True)


def test_scan_extension_stats(sample_tree):
    result = scan(str(sample_tree))
    exts = {s.extension for s in result.extension_stats}
    assert '.txt' in exts
    assert '.mp4' in exts


def test_scan_extension_percentages_sum_to_100(sample_tree):
    result = scan(str(sample_tree))
    total = sum(s.percentage for s in result.extension_stats)
    assert abs(total - 100.0) < 0.5


def test_scan_root_node_size(sample_tree):
    result = scan(str(sample_tree))
    assert result.root_node.logical_size == 850


def test_scan_invalid_path():
    result = scan('/nonexistent/path/xyz_does_not_exist')
    assert len(result.errors) > 0
    assert result.total_files == 0


def test_scan_progress_called(sample_tree):
    calls = []
    scan(str(sample_tree), progress_callback=lambda p: calls.append(p))
    assert len(calls) > 0


def test_scan_cancel_does_not_crash(sample_tree):
    flag = threading.Event()
    flag.set()  # Already cancelled
    result = scan(str(sample_tree), cancel_flag=flag)
    assert result is not None


def test_scan_duration_positive(sample_tree):
    result = scan(str(sample_tree))
    assert result.duration > 0
```

- [ ] **Step 2: Lancer les tests — vérifier qu'ils échouent**

```bash
cd disksense && python -m pytest tests/test_scanner.py -v 2>&1 | head -20
```

Expected: `ModuleNotFoundError: No module named 'core.scanner'`

- [ ] **Step 3: Créer `disksense/core/scanner.py`**

```python
import os
import time
import threading
from collections import defaultdict
from pathlib import Path

from .models import (
    ScanNode, FileEntry, ExtensionStat,
    ScanProgress, ScanResult,
)


def _get_allocated(stat: os.stat_result) -> int:
    if hasattr(stat, 'st_blocks'):
        return stat.st_blocks * 512
    return stat.st_size


def scan(
    root_path: str,
    progress_callback=None,
    cancel_flag: threading.Event | None = None,
) -> ScanResult:
    start = time.time()
    errors: list[str] = []
    all_files: list[FileEntry] = []
    ext_map: dict[str, list[int]] = defaultdict(list)
    dirs_count = [0]
    bytes_scanned = [0]

    def _walk(node: ScanNode) -> None:
        if cancel_flag and cancel_flag.is_set():
            return
        try:
            entries = list(os.scandir(node.path))
        except (PermissionError, OSError) as e:
            errors.append(str(e))
            return

        for entry in entries:
            if cancel_flag and cancel_flag.is_set():
                return
            try:
                stat = entry.stat(follow_symlinks=False)
            except OSError as e:
                errors.append(str(e))
                continue

            if entry.is_symlink():
                continue

            if entry.is_dir(follow_symlinks=False):
                child = ScanNode(
                    path=Path(entry.path),
                    name=entry.name,
                    is_dir=True,
                    modified=stat.st_mtime,
                )
                node.children.append(child)
                dirs_count[0] += 1
                if progress_callback:
                    progress_callback(ScanProgress(
                        files_scanned=len(all_files),
                        dirs_scanned=dirs_count[0],
                        bytes_scanned=bytes_scanned[0],
                        current_path=entry.path,
                    ))
                _walk(child)
                node.logical_size += child.logical_size
                node.allocated_size += child.allocated_size
            else:
                logical = stat.st_size
                allocated = _get_allocated(stat)
                child = ScanNode(
                    path=Path(entry.path),
                    name=entry.name,
                    is_dir=False,
                    logical_size=logical,
                    allocated_size=allocated,
                    modified=stat.st_mtime,
                )
                node.children.append(child)
                node.logical_size += logical
                node.allocated_size += allocated
                bytes_scanned[0] += logical

                all_files.append(FileEntry(
                    path=Path(entry.path),
                    name=entry.name,
                    logical_size=logical,
                    allocated_size=allocated,
                    modified=stat.st_mtime,
                ))
                ext = Path(entry.name).suffix.lower() or '(none)'
                ext_map[ext].append(logical)

                if progress_callback:
                    progress_callback(ScanProgress(
                        files_scanned=len(all_files),
                        dirs_scanned=dirs_count[0],
                        bytes_scanned=bytes_scanned[0],
                        current_path=entry.path,
                    ))

    root = Path(root_path)
    if not root.exists():
        errors.append(f"Path not found: {root_path}")
        dummy = ScanNode(path=root, name=root.name or root_path, is_dir=True)
        return ScanResult(
            root_node=dummy, top_files=[], extension_stats=[],
            duplicate_groups=[], errors=errors,
            total_files=0, total_dirs=0, total_size=0,
            duration=time.time() - start,
        )

    try:
        root_modified = root.stat().st_mtime
    except OSError:
        root_modified = 0.0

    root_node = ScanNode(
        path=root,
        name=root.name or root_path,
        is_dir=True,
        modified=root_modified,
    )
    _walk(root_node)

    total_size = root_node.logical_size
    top_files = sorted(all_files, key=lambda f: f.logical_size, reverse=True)[:100]

    ext_stats: list[ExtensionStat] = []
    for ext, sizes in ext_map.items():
        total = sum(sizes)
        pct = (total / total_size * 100) if total_size > 0 else 0.0
        ext_stats.append(ExtensionStat(
            extension=ext,
            count=len(sizes),
            total_size=total,
            percentage=round(pct, 2),
        ))
    ext_stats.sort(key=lambda e: e.total_size, reverse=True)

    return ScanResult(
        root_node=root_node,
        top_files=top_files,
        extension_stats=ext_stats,
        duplicate_groups=[],
        errors=errors,
        total_files=len(all_files),
        total_dirs=dirs_count[0],
        total_size=total_size,
        duration=time.time() - start,
    )
```

- [ ] **Step 4: Lancer les tests — vérifier qu'ils passent**

```bash
cd disksense && python -m pytest tests/test_scanner.py -v
```

Expected: tous les tests `PASSED`

- [ ] **Step 5: Commit**

```bash
git add disksense/core/scanner.py disksense/tests/test_scanner.py
git commit -m "feat(disksense): scanner with TDD"
```

---

### Task 4: Duplicate Detector (TDD)

**Files:**
- Create: `disksense/tests/test_duplicate_detector.py`
- Create: `disksense/core/duplicate_detector.py`

- [ ] **Step 1: Écrire `disksense/tests/test_duplicate_detector.py`**

```python
import threading
from pathlib import Path
import pytest
from core.duplicate_detector import detect_duplicates
from core.models import FileEntry, DuplicateGroup


@pytest.fixture
def files_with_duplicates(tmp_path):
    content_a = b'hello world' * 100
    content_b = b'different content' * 100

    f1 = tmp_path / 'a1.txt'
    f2 = tmp_path / 'a2.txt'
    f3 = tmp_path / 'b1.txt'
    f4 = tmp_path / 'unique.txt'

    f1.write_bytes(content_a)
    f2.write_bytes(content_a)
    f3.write_bytes(content_b)
    f4.write_bytes(content_b)

    return [
        FileEntry(path=f1, name='a1.txt', logical_size=len(content_a), allocated_size=len(content_a), modified=0),
        FileEntry(path=f2, name='a2.txt', logical_size=len(content_a), allocated_size=len(content_a), modified=0),
        FileEntry(path=f3, name='b1.txt', logical_size=len(content_b), allocated_size=len(content_b), modified=0),
        FileEntry(path=f4, name='unique.txt', logical_size=len(content_b), allocated_size=len(content_b), modified=0),
    ]


def test_detect_finds_duplicates(files_with_duplicates):
    groups = detect_duplicates(files_with_duplicates)
    assert len(groups) == 2  # both content_a and content_b have 2 copies


def test_detect_group_has_two_files(files_with_duplicates):
    groups = detect_duplicates(files_with_duplicates)
    for group in groups:
        assert len(group.files) == 2


def test_detect_wasted_space(files_with_duplicates):
    groups = detect_duplicates(files_with_duplicates)
    for group in groups:
        assert group.wasted_space == group.file_size


def test_detect_empty_list():
    groups = detect_duplicates([])
    assert groups == []


def test_detect_no_duplicates(tmp_path):
    files = []
    for i in range(3):
        f = tmp_path / f'file{i}.txt'
        f.write_bytes(f'unique content {i}'.encode())
        files.append(FileEntry(
            path=f, name=f.name,
            logical_size=f.stat().st_size,
            allocated_size=f.stat().st_size,
            modified=0,
        ))
    groups = detect_duplicates(files)
    assert groups == []


def test_detect_progress_called(files_with_duplicates):
    calls = []
    detect_duplicates(files_with_duplicates, progress_callback=lambda p: calls.append(p))
    assert len(calls) > 0


def test_detect_cancel_does_not_crash(files_with_duplicates):
    flag = threading.Event()
    flag.set()
    result = detect_duplicates(files_with_duplicates, cancel_flag=flag)
    assert isinstance(result, list)
```

- [ ] **Step 2: Lancer les tests — vérifier qu'ils échouent**

```bash
cd disksense && python -m pytest tests/test_duplicate_detector.py -v 2>&1 | head -10
```

Expected: `ModuleNotFoundError: No module named 'core.duplicate_detector'`

- [ ] **Step 3: Créer `disksense/core/duplicate_detector.py`**

```python
import hashlib
import threading
from collections import defaultdict
from pathlib import Path

from .models import FileEntry, DuplicateGroup, ScanProgress


def _md5(path: Path) -> str | None:
    h = hashlib.md5()
    try:
        with open(path, 'rb') as f:
            for chunk in iter(lambda: f.read(65536), b''):
                h.update(chunk)
        return h.hexdigest()
    except OSError:
        return None


def detect_duplicates(
    files: list[FileEntry],
    progress_callback=None,
    cancel_flag: threading.Event | None = None,
) -> list[DuplicateGroup]:
    # First pass: group by size (only files with same size can be duplicates)
    by_size: dict[int, list[FileEntry]] = defaultdict(list)
    for fe in files:
        by_size[fe.logical_size].append(fe)

    candidates = [group for group in by_size.values() if len(group) > 1]

    # Second pass: hash candidates
    by_hash: dict[str, list[Path]] = defaultdict(list)
    sizes: dict[str, int] = {}
    processed = 0

    for group in candidates:
        for fe in group:
            if cancel_flag and cancel_flag.is_set():
                break
            digest = _md5(fe.path)
            if digest:
                by_hash[digest].append(fe.path)
                sizes[digest] = fe.logical_size
            processed += 1
            if progress_callback:
                progress_callback(ScanProgress(
                    files_scanned=processed,
                    is_hashing=True,
                ))
        if cancel_flag and cancel_flag.is_set():
            break

    return [
        DuplicateGroup(
            file_hash=digest,
            file_size=sizes[digest],
            files=paths,
        )
        for digest, paths in by_hash.items()
        if len(paths) > 1
    ]
```

- [ ] **Step 4: Lancer les tests — vérifier qu'ils passent**

```bash
cd disksense && python -m pytest tests/test_duplicate_detector.py -v
```

Expected: tous les tests `PASSED`

- [ ] **Step 5: Commit**

```bash
git add disksense/core/duplicate_detector.py disksense/tests/test_duplicate_detector.py
git commit -m "feat(disksense): duplicate detector with TDD"
```

---

### Task 5: Exporter (TDD)

**Files:**
- Create: `disksense/tests/test_exporter.py`
- Create: `disksense/core/exporter.py`

- [ ] **Step 1: Écrire `disksense/tests/test_exporter.py`**

```python
import csv
import json
from pathlib import Path
import pytest
from core.exporter import export_csv, export_json
from core.models import (
    ScanResult, ScanNode, FileEntry, ExtensionStat, DuplicateGroup
)


@pytest.fixture
def sample_result(tmp_path):
    root = ScanNode(path=tmp_path, name='root', is_dir=True, logical_size=1000)
    return ScanResult(
        root_node=root,
        top_files=[
            FileEntry(path=tmp_path / 'a.txt', name='a.txt',
                      logical_size=800, allocated_size=800, modified=0),
            FileEntry(path=tmp_path / 'b.mp4', name='b.mp4',
                      logical_size=200, allocated_size=200, modified=0),
        ],
        extension_stats=[
            ExtensionStat(extension='.txt', count=1, total_size=800, percentage=80.0),
            ExtensionStat(extension='.mp4', count=1, total_size=200, percentage=20.0),
        ],
        duplicate_groups=[],
        errors=[],
        total_files=2,
        total_dirs=0,
        total_size=1000,
        duration=1.5,
    )


def test_export_csv_creates_file(sample_result, tmp_path):
    out = tmp_path / 'report.csv'
    export_csv(sample_result, str(out))
    assert out.exists()


def test_export_csv_has_header(sample_result, tmp_path):
    out = tmp_path / 'report.csv'
    export_csv(sample_result, str(out))
    with open(out, newline='', encoding='utf-8') as f:
        reader = csv.DictReader(f)
        assert 'name' in reader.fieldnames
        assert 'logical_size' in reader.fieldnames
        assert 'path' in reader.fieldnames


def test_export_csv_row_count(sample_result, tmp_path):
    out = tmp_path / 'report.csv'
    export_csv(sample_result, str(out))
    with open(out, newline='', encoding='utf-8') as f:
        rows = list(csv.DictReader(f))
    assert len(rows) == 2


def test_export_json_creates_file(sample_result, tmp_path):
    out = tmp_path / 'report.json'
    export_json(sample_result, str(out))
    assert out.exists()


def test_export_json_structure(sample_result, tmp_path):
    out = tmp_path / 'report.json'
    export_json(sample_result, str(out))
    data = json.loads(out.read_text(encoding='utf-8'))
    assert 'top_files' in data
    assert 'extension_stats' in data
    assert 'duplicate_groups' in data
    assert 'summary' in data


def test_export_json_top_files(sample_result, tmp_path):
    out = tmp_path / 'report.json'
    export_json(sample_result, str(out))
    data = json.loads(out.read_text(encoding='utf-8'))
    assert len(data['top_files']) == 2
    assert data['top_files'][0]['name'] == 'a.txt'
```

- [ ] **Step 2: Lancer les tests — vérifier qu'ils échouent**

```bash
cd disksense && python -m pytest tests/test_exporter.py -v 2>&1 | head -10
```

Expected: `ModuleNotFoundError: No module named 'core.exporter'`

- [ ] **Step 3: Créer `disksense/core/exporter.py`**

```python
import csv
import json
from pathlib import Path
from .models import ScanResult


def export_csv(result: ScanResult, path: str) -> None:
    fieldnames = ['name', 'path', 'logical_size', 'allocated_size', 'modified']
    with open(path, 'w', newline='', encoding='utf-8') as f:
        writer = csv.DictWriter(f, fieldnames=fieldnames)
        writer.writeheader()
        for fe in result.top_files:
            writer.writerow({
                'name': fe.name,
                'path': str(fe.path),
                'logical_size': fe.logical_size,
                'allocated_size': fe.allocated_size,
                'modified': fe.modified,
            })


def export_json(result: ScanResult, path: str) -> None:
    data = {
        'summary': {
            'total_files': result.total_files,
            'total_dirs': result.total_dirs,
            'total_size': result.total_size,
            'duration': result.duration,
        },
        'top_files': [
            {
                'name': fe.name,
                'path': str(fe.path),
                'logical_size': fe.logical_size,
                'allocated_size': fe.allocated_size,
                'modified': fe.modified,
            }
            for fe in result.top_files
        ],
        'extension_stats': [
            {
                'extension': es.extension,
                'count': es.count,
                'total_size': es.total_size,
                'percentage': es.percentage,
            }
            for es in result.extension_stats
        ],
        'duplicate_groups': [
            {
                'hash': dg.file_hash,
                'file_size': dg.file_size,
                'wasted_space': dg.wasted_space,
                'files': [str(p) for p in dg.files],
            }
            for dg in result.duplicate_groups
        ],
        'errors': result.errors,
    }
    with open(path, 'w', encoding='utf-8') as f:
        json.dump(data, f, indent=2, ensure_ascii=False)
```

- [ ] **Step 4: Lancer les tests — vérifier qu'ils passent**

```bash
cd disksense && python -m pytest tests/test_exporter.py -v
```

Expected: tous les tests `PASSED`

- [ ] **Step 5: Lancer tous les tests core**

```bash
cd disksense && python -m pytest tests/ -v
```

Expected: tous les tests `PASSED`

- [ ] **Step 6: Commit**

```bash
git add disksense/core/exporter.py disksense/tests/test_exporter.py
git commit -m "feat(disksense): exporter CSV/JSON with TDD"
```

---

### Task 6: i18n

**Files:**
- Create: `disksense/i18n/fr.py`
- Create: `disksense/i18n/en.py`
- Create: `disksense/i18n/__init__.py` (update)

- [ ] **Step 1: Créer `disksense/i18n/fr.py`**

```python
STRINGS = {
    'app_title': 'DiskSense Pro',
    'browse': 'Parcourir',
    'scan': 'Scanner',
    'stop': 'Arrêter',
    'export': 'Exporter',
    'theme': 'Thème',
    'path_placeholder': 'Chemin du dossier...',
    'tab_files': 'Top Fichiers',
    'tab_extensions': 'Extensions',
    'tab_duplicates': 'Doublons',
    'tab_errors': 'Erreurs',
    'col_name': 'Nom',
    'col_size': 'Taille',
    'col_on_disk': 'Sur disque',
    'col_modified': 'Modifié',
    'col_extension': 'Extension',
    'col_count': 'Fichiers',
    'col_total_size': 'Taille totale',
    'col_percent': '%',
    'col_wasted': 'Espace perdu',
    'col_copies': 'Copies',
    'details_name': 'NOM',
    'details_type': 'TYPE',
    'details_size': 'TAILLE',
    'details_on_disk': 'SUR DISQUE',
    'details_path': 'CHEMIN',
    'details_modified': 'MODIFIÉ',
    'details_empty': 'Aucune sélection',
    'type_file': 'Fichier',
    'type_folder': 'Dossier',
    'status_ready': 'Prêt',
    'status_scanning': 'Scan en cours...',
    'status_hashing': 'Détection des doublons...',
    'status_done': 'Terminé en {duration:.1f}s — {files:,} fichiers · {dirs:,} dossiers · {size}',
    'status_cancelled': 'Scan annulé',
    'status_error': 'Erreur : {msg}',
    'no_data': 'Aucun résultat',
    'export_filter': 'CSV (*.csv);;JSON (*.json)',
    'export_error': 'Échec de l\'export : {msg}',
    'folder_dialog': 'Sélectionner un dossier',
    'language': 'Langue',
    'menu_file': 'Fichier',
    'menu_view': 'Vue',
}
```

- [ ] **Step 2: Créer `disksense/i18n/en.py`**

```python
STRINGS = {
    'app_title': 'DiskSense Pro',
    'browse': 'Browse',
    'scan': 'Scan',
    'stop': 'Stop',
    'export': 'Export',
    'theme': 'Theme',
    'path_placeholder': 'Folder path...',
    'tab_files': 'Top Files',
    'tab_extensions': 'Extensions',
    'tab_duplicates': 'Duplicates',
    'tab_errors': 'Errors',
    'col_name': 'Name',
    'col_size': 'Size',
    'col_on_disk': 'On Disk',
    'col_modified': 'Modified',
    'col_extension': 'Extension',
    'col_count': 'Files',
    'col_total_size': 'Total Size',
    'col_percent': '%',
    'col_wasted': 'Wasted',
    'col_copies': 'Copies',
    'details_name': 'NAME',
    'details_type': 'TYPE',
    'details_size': 'SIZE',
    'details_on_disk': 'ON DISK',
    'details_path': 'PATH',
    'details_modified': 'MODIFIED',
    'details_empty': 'No selection',
    'type_file': 'File',
    'type_folder': 'Folder',
    'status_ready': 'Ready',
    'status_scanning': 'Scanning...',
    'status_hashing': 'Detecting duplicates...',
    'status_done': 'Done in {duration:.1f}s — {files:,} files · {dirs:,} dirs · {size}',
    'status_cancelled': 'Scan cancelled',
    'status_error': 'Error: {msg}',
    'no_data': 'No results',
    'export_filter': 'CSV (*.csv);;JSON (*.json)',
    'export_error': 'Export failed: {msg}',
    'folder_dialog': 'Select folder',
    'language': 'Language',
    'menu_file': 'File',
    'menu_view': 'View',
}
```

- [ ] **Step 3: Créer `disksense/i18n/__init__.py`**

```python
import locale
from . import fr, en

_LANGS = {'fr': fr.STRINGS, 'en': en.STRINGS}
_current = en.STRINGS


def init():
    """Auto-detect system language, default to English."""
    global _current
    try:
        lang = locale.getdefaultlocale()[0] or ''
        code = lang[:2].lower()
    except Exception:
        code = 'en'
    _current = _LANGS.get(code, en.STRINGS)


def set_language(code: str) -> None:
    global _current
    _current = _LANGS.get(code, en.STRINGS)


def t(key: str, **kwargs) -> str:
    text = _current.get(key, en.STRINGS.get(key, key))
    return text.format(**kwargs) if kwargs else text
```

- [ ] **Step 4: Commit**

```bash
git add disksense/i18n/
git commit -m "feat(disksense): i18n FR/EN"
```

---

### Task 7: Themes & Utils

**Files:**
- Create: `disksense/ui/themes.py`
- Create: `disksense/ui/utils.py`

- [ ] **Step 1: Créer `disksense/ui/utils.py`**

```python
import datetime


def format_size(size: int) -> str:
    if size < 1024:
        return f"{size} B"
    elif size < 1024 ** 2:
        return f"{size / 1024:.1f} KB"
    elif size < 1024 ** 3:
        return f"{size / 1024 ** 2:.1f} MB"
    elif size < 1024 ** 4:
        return f"{size / 1024 ** 3:.1f} GB"
    else:
        return f"{size / 1024 ** 4:.1f} TB"


def format_date(timestamp: float) -> str:
    if timestamp == 0:
        return '—'
    try:
        return datetime.datetime.fromtimestamp(timestamp).strftime('%Y-%m-%d %H:%M')
    except (OSError, OverflowError):
        return '—'
```

- [ ] **Step 2: Créer `disksense/ui/themes.py`**

```python
DARK = """
QMainWindow, QDialog, QWidget {
    background-color: #0F172A;
    color: #E2E8F0;
    font-size: 13px;
}
QTabWidget::pane {
    border: 1px solid #334155;
    background: #0F172A;
}
QTabBar::tab {
    background: #1E293B;
    color: #94A3B8;
    padding: 6px 16px;
    border: none;
    border-right: 1px solid #334155;
}
QTabBar::tab:selected {
    background: #0F172A;
    color: #E2E8F0;
    border-bottom: 2px solid #6366F1;
}
QTabBar::tab:hover:!selected {
    color: #E2E8F0;
}
QTreeWidget {
    background: #0F172A;
    border: none;
    color: #E2E8F0;
    outline: none;
}
QTreeWidget::item {
    padding: 2px 0;
}
QTreeWidget::item:selected {
    background: #1E293B;
    color: #E2E8F0;
}
QTreeWidget::item:hover {
    background: #1E293B44;
}
QTableWidget, QTableView {
    background: #0F172A;
    border: none;
    color: #E2E8F0;
    gridline-color: #334155;
    outline: none;
    selection-background-color: #1E293B;
}
QTableWidget::item:selected, QTableView::item:selected {
    background: #1E293B;
    color: #E2E8F0;
}
QHeaderView::section {
    background: #1E293B;
    color: #94A3B8;
    border: none;
    border-right: 1px solid #334155;
    border-bottom: 1px solid #334155;
    padding: 4px 8px;
    font-size: 11px;
    font-weight: bold;
}
QScrollBar:vertical {
    background: #1E293B;
    width: 8px;
    border: none;
}
QScrollBar::handle:vertical {
    background: #334155;
    border-radius: 4px;
    min-height: 20px;
}
QScrollBar::add-line:vertical, QScrollBar::sub-line:vertical { height: 0; }
QScrollBar:horizontal {
    background: #1E293B;
    height: 8px;
    border: none;
}
QScrollBar::handle:horizontal {
    background: #334155;
    border-radius: 4px;
}
QScrollBar::add-line:horizontal, QScrollBar::sub-line:horizontal { width: 0; }
QLineEdit {
    background: #1E293B;
    border: 1px solid #334155;
    color: #E2E8F0;
    padding: 5px 10px;
    border-radius: 4px;
    font-size: 13px;
}
QLineEdit:focus {
    border-color: #6366F1;
}
QPushButton {
    background: #6366F1;
    color: white;
    border: none;
    padding: 6px 14px;
    border-radius: 4px;
    font-size: 13px;
    min-width: 60px;
}
QPushButton:hover {
    background: #818CF8;
}
QPushButton:disabled {
    background: #334155;
    color: #64748B;
}
QStatusBar {
    background: #1E293B;
    color: #94A3B8;
    border-top: 1px solid #334155;
    font-size: 11px;
}
QSplitter::handle {
    background: #334155;
}
QLabel {
    color: #E2E8F0;
    background: transparent;
}
QLabel[class="label-secondary"] {
    color: #94A3B8;
    font-size: 10px;
    font-weight: bold;
}
"""

LIGHT = """
QMainWindow, QDialog, QWidget {
    background-color: #F8FAFC;
    color: #0F172A;
    font-size: 13px;
}
QTabWidget::pane {
    border: 1px solid #CBD5E1;
    background: #F8FAFC;
}
QTabBar::tab {
    background: #E2E8F0;
    color: #64748B;
    padding: 6px 16px;
    border: none;
    border-right: 1px solid #CBD5E1;
}
QTabBar::tab:selected {
    background: #F8FAFC;
    color: #0F172A;
    border-bottom: 2px solid #6366F1;
}
QTreeWidget {
    background: #F8FAFC;
    border: none;
    color: #0F172A;
    outline: none;
}
QTreeWidget::item:selected {
    background: #E2E8F0;
    color: #0F172A;
}
QTableWidget, QTableView {
    background: #F8FAFC;
    border: none;
    color: #0F172A;
    gridline-color: #CBD5E1;
    outline: none;
    selection-background-color: #E2E8F0;
}
QHeaderView::section {
    background: #E2E8F0;
    color: #64748B;
    border: none;
    border-right: 1px solid #CBD5E1;
    border-bottom: 1px solid #CBD5E1;
    padding: 4px 8px;
    font-size: 11px;
    font-weight: bold;
}
QScrollBar:vertical {
    background: #E2E8F0;
    width: 8px;
    border: none;
}
QScrollBar::handle:vertical {
    background: #CBD5E1;
    border-radius: 4px;
}
QScrollBar::add-line:vertical, QScrollBar::sub-line:vertical { height: 0; }
QScrollBar:horizontal {
    background: #E2E8F0;
    height: 8px;
    border: none;
}
QScrollBar::handle:horizontal {
    background: #CBD5E1;
    border-radius: 4px;
}
QScrollBar::add-line:horizontal, QScrollBar::sub-line:horizontal { width: 0; }
QLineEdit {
    background: white;
    border: 1px solid #CBD5E1;
    color: #0F172A;
    padding: 5px 10px;
    border-radius: 4px;
}
QLineEdit:focus {
    border-color: #6366F1;
}
QPushButton {
    background: #6366F1;
    color: white;
    border: none;
    padding: 6px 14px;
    border-radius: 4px;
    min-width: 60px;
}
QPushButton:hover {
    background: #818CF8;
}
QPushButton:disabled {
    background: #CBD5E1;
    color: #94A3B8;
}
QStatusBar {
    background: #E2E8F0;
    color: #64748B;
    border-top: 1px solid #CBD5E1;
    font-size: 11px;
}
QSplitter::handle {
    background: #CBD5E1;
}
QLabel {
    color: #0F172A;
    background: transparent;
}
"""

_current = 'dark'


def apply(app, name: str) -> None:
    global _current
    _current = name.lower()
    app.setStyleSheet(DARK if _current == 'dark' else LIGHT)


def current() -> str:
    return _current
```

- [ ] **Step 3: Commit**

```bash
git add disksense/ui/themes.py disksense/ui/utils.py
git commit -m "feat(disksense): themes QSS dark/light + utils"
```

---

### Task 8: Scan Worker

**Files:**
- Create: `disksense/ui/scan_worker.py`

- [ ] **Step 1: Créer `disksense/ui/scan_worker.py`**

```python
import threading
from PyQt6.QtCore import QThread, pyqtSignal
from core.scanner import scan
from core.duplicate_detector import detect_duplicates
from core.models import ScanProgress, ScanResult


class ScanWorker(QThread):
    progress = pyqtSignal(ScanProgress)
    finished = pyqtSignal(ScanResult)

    def __init__(self, path: str) -> None:
        super().__init__()
        self._path = path
        self._cancel = threading.Event()

    def run(self) -> None:
        result = scan(
            self._path,
            progress_callback=lambda p: self.progress.emit(p),
            cancel_flag=self._cancel,
        )
        if not self._cancel.is_set():
            groups = detect_duplicates(
                result.top_files,
                progress_callback=lambda p: self.progress.emit(p),
                cancel_flag=self._cancel,
            )
            result.duplicate_groups = groups
        self.finished.emit(result)

    def cancel(self) -> None:
        self._cancel.set()
```

- [ ] **Step 2: Commit**

```bash
git add disksense/ui/scan_worker.py
git commit -m "feat(disksense): QThread scan worker"
```

---

### Task 9: Details Panel

**Files:**
- Create: `disksense/ui/panels/details_panel.py`

- [ ] **Step 1: Créer `disksense/ui/panels/details_panel.py`**

```python
from PyQt6.QtWidgets import QWidget, QVBoxLayout, QLabel
from PyQt6.QtCore import Qt
from core.models import ScanNode
from i18n import t
from ui.utils import format_size, format_date


class DetailsPanel(QWidget):
    def __init__(self, parent=None):
        super().__init__(parent)
        self._layout = QVBoxLayout(self)
        self._layout.setContentsMargins(12, 12, 12, 12)
        self._layout.setSpacing(6)

        self._empty_label = QLabel(t('details_empty'))
        self._empty_label.setAlignment(Qt.AlignmentFlag.AlignCenter)
        self._empty_label.setStyleSheet("color: #64748B; font-style: italic;")
        self._layout.addWidget(self._empty_label)

        self._content = QWidget()
        self._content_layout = QVBoxLayout(self._content)
        self._content_layout.setSpacing(4)
        self._content_layout.setContentsMargins(0, 0, 0, 0)
        self._layout.addWidget(self._content)
        self._content.hide()

        self._labels: dict[str, QLabel] = {}
        for key in ('details_name', 'details_type', 'details_size',
                    'details_on_disk', 'details_path', 'details_modified'):
            lbl = QLabel(t(key))
            lbl.setStyleSheet("color: #94A3B8; font-size: 10px; font-weight: bold;")
            val = QLabel()
            val.setWordWrap(True)
            val.setTextInteractionFlags(Qt.TextInteractionFlag.TextSelectableByMouse)
            self._content_layout.addWidget(lbl)
            self._content_layout.addWidget(val)
            self._labels[key] = val

        self._content_layout.addStretch()
        self._layout.addStretch()

    def load(self, node: ScanNode | None) -> None:
        if node is None:
            self._empty_label.show()
            self._content.hide()
            return
        self._empty_label.hide()
        self._content.show()
        self._labels['details_name'].setText(node.name)
        self._labels['details_type'].setText(
            t('type_folder') if node.is_dir else t('type_file')
        )
        self._labels['details_size'].setText(format_size(node.logical_size))
        self._labels['details_on_disk'].setText(format_size(node.allocated_size))
        self._labels['details_path'].setText(str(node.path))
        self._labels['details_modified'].setText(format_date(node.modified))
```

- [ ] **Step 2: Commit**

```bash
git add disksense/ui/panels/details_panel.py
git commit -m "feat(disksense): DetailsPanel"
```

---

### Task 10: Tree Panel

**Files:**
- Create: `disksense/ui/panels/tree_panel.py`

- [ ] **Step 1: Créer `disksense/ui/panels/tree_panel.py`**

```python
from PyQt6.QtWidgets import QWidget, QVBoxLayout, QTreeWidget, QTreeWidgetItem, QLabel
from PyQt6.QtCore import Qt, pyqtSignal
from core.models import ScanNode
from i18n import t
from ui.utils import format_size


class TreePanel(QWidget):
    node_selected = pyqtSignal(object)  # ScanNode | None

    def __init__(self, parent=None):
        super().__init__(parent)
        layout = QVBoxLayout(self)
        layout.setContentsMargins(0, 0, 0, 0)
        layout.setSpacing(0)

        self._tree = QTreeWidget()
        self._tree.setHeaderHidden(True)
        self._tree.setColumnCount(2)
        self._tree.header().setStretchLastSection(False)
        from PyQt6.QtWidgets import QHeaderView
        self._tree.header().setSectionResizeMode(0, QHeaderView.ResizeMode.Stretch)
        self._tree.header().setSectionResizeMode(1, QHeaderView.ResizeMode.ResizeToContents)
        self._tree.itemSelectionChanged.connect(self._on_selection)
        layout.addWidget(self._tree)

        self._empty = QLabel(t('no_data'))
        self._empty.setAlignment(Qt.AlignmentFlag.AlignCenter)
        self._empty.setStyleSheet("color: #64748B; font-style: italic;")
        layout.addWidget(self._empty)
        self._empty.hide()

    def load(self, root: ScanNode | None) -> None:
        self._tree.clear()
        if root is None:
            self._tree.hide()
            self._empty.show()
            return
        self._tree.show()
        self._empty.hide()
        item = self._make_item(root)
        self._tree.addTopLevelItem(item)
        item.setExpanded(True)

    def _make_item(self, node: ScanNode) -> QTreeWidgetItem:
        icon = '📁' if node.is_dir else '📄'
        item = QTreeWidgetItem([f"{icon} {node.name}", format_size(node.logical_size)])
        item.setData(0, Qt.ItemDataRole.UserRole, node)
        item.setTextAlignment(1, Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter)
        for child in sorted(node.children, key=lambda n: (-n.is_dir, -n.logical_size)):
            item.addChild(self._make_item(child))
        return item

    def _on_selection(self) -> None:
        items = self._tree.selectedItems()
        if items:
            node = items[0].data(0, Qt.ItemDataRole.UserRole)
            self.node_selected.emit(node)
        else:
            self.node_selected.emit(None)
```

- [ ] **Step 2: Commit**

```bash
git add disksense/ui/panels/tree_panel.py
git commit -m "feat(disksense): TreePanel"
```

---

### Task 11: File List Panel

**Files:**
- Create: `disksense/ui/panels/filelist_panel.py`

- [ ] **Step 1: Créer `disksense/ui/panels/filelist_panel.py`**

```python
from PyQt6.QtWidgets import (
    QWidget, QVBoxLayout, QTableWidget, QTableWidgetItem, QLabel, QHeaderView
)
from PyQt6.QtCore import Qt
from core.models import FileEntry
from i18n import t
from ui.utils import format_size, format_date


class FileListPanel(QWidget):
    def __init__(self, parent=None):
        super().__init__(parent)
        layout = QVBoxLayout(self)
        layout.setContentsMargins(0, 0, 0, 0)

        self._table = QTableWidget(0, 4)
        self._table.setHorizontalHeaderLabels([
            t('col_name'), t('col_size'), t('col_on_disk'), t('col_modified')
        ])
        self._table.horizontalHeader().setSectionResizeMode(0, QHeaderView.ResizeMode.Stretch)
        self._table.horizontalHeader().setSectionResizeMode(1, QHeaderView.ResizeMode.ResizeToContents)
        self._table.horizontalHeader().setSectionResizeMode(2, QHeaderView.ResizeMode.ResizeToContents)
        self._table.horizontalHeader().setSectionResizeMode(3, QHeaderView.ResizeMode.ResizeToContents)
        self._table.setSelectionBehavior(QTableWidget.SelectionBehavior.SelectRows)
        self._table.setEditTriggers(QTableWidget.EditTrigger.NoEditTriggers)
        self._table.setSortingEnabled(True)
        self._table.verticalHeader().setVisible(False)
        self._table.setShowGrid(True)
        layout.addWidget(self._table)

        self._empty = QLabel(t('no_data'))
        self._empty.setAlignment(Qt.AlignmentFlag.AlignCenter)
        self._empty.setStyleSheet("color: #64748B; font-style: italic;")
        layout.addWidget(self._empty)
        self._empty.hide()

    def load(self, files: list[FileEntry]) -> None:
        self._table.setSortingEnabled(False)
        self._table.setRowCount(0)
        if not files:
            self._table.hide()
            self._empty.show()
            return
        self._table.show()
        self._empty.hide()
        self._table.setRowCount(len(files))
        for row, fe in enumerate(files):
            self._table.setItem(row, 0, QTableWidgetItem(fe.name))
            size_item = QTableWidgetItem(format_size(fe.logical_size))
            size_item.setData(Qt.ItemDataRole.UserRole, fe.logical_size)
            size_item.setTextAlignment(Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter)
            self._table.setItem(row, 1, size_item)
            disk_item = QTableWidgetItem(format_size(fe.allocated_size))
            disk_item.setData(Qt.ItemDataRole.UserRole, fe.allocated_size)
            disk_item.setTextAlignment(Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter)
            self._table.setItem(row, 2, disk_item)
            self._table.setItem(row, 3, QTableWidgetItem(format_date(fe.modified)))
        self._table.setSortingEnabled(True)
        self._table.sortItems(1, Qt.SortOrder.DescendingOrder)
```

- [ ] **Step 2: Commit**

```bash
git add disksense/ui/panels/filelist_panel.py
git commit -m "feat(disksense): FileListPanel"
```

---

### Task 12: Extension Panel

**Files:**
- Create: `disksense/ui/panels/extension_panel.py`

- [ ] **Step 1: Créer `disksense/ui/panels/extension_panel.py`**

```python
from PyQt6.QtWidgets import (
    QWidget, QVBoxLayout, QTableWidget, QTableWidgetItem, QLabel, QHeaderView
)
from PyQt6.QtCore import Qt
from core.models import ExtensionStat
from i18n import t
from ui.utils import format_size


class ExtensionPanel(QWidget):
    def __init__(self, parent=None):
        super().__init__(parent)
        layout = QVBoxLayout(self)
        layout.setContentsMargins(0, 0, 0, 0)

        self._table = QTableWidget(0, 4)
        self._table.setHorizontalHeaderLabels([
            t('col_extension'), t('col_count'), t('col_total_size'), t('col_percent')
        ])
        self._table.horizontalHeader().setSectionResizeMode(0, QHeaderView.ResizeMode.ResizeToContents)
        self._table.horizontalHeader().setSectionResizeMode(1, QHeaderView.ResizeMode.ResizeToContents)
        self._table.horizontalHeader().setSectionResizeMode(2, QHeaderView.ResizeMode.Stretch)
        self._table.horizontalHeader().setSectionResizeMode(3, QHeaderView.ResizeMode.ResizeToContents)
        self._table.setSelectionBehavior(QTableWidget.SelectionBehavior.SelectRows)
        self._table.setEditTriggers(QTableWidget.EditTrigger.NoEditTriggers)
        self._table.setSortingEnabled(True)
        self._table.verticalHeader().setVisible(False)
        layout.addWidget(self._table)

        self._empty = QLabel(t('no_data'))
        self._empty.setAlignment(Qt.AlignmentFlag.AlignCenter)
        self._empty.setStyleSheet("color: #64748B; font-style: italic;")
        layout.addWidget(self._empty)
        self._empty.hide()

    def load(self, stats: list[ExtensionStat]) -> None:
        self._table.setSortingEnabled(False)
        self._table.setRowCount(0)
        if not stats:
            self._table.hide()
            self._empty.show()
            return
        self._table.show()
        self._empty.hide()
        self._table.setRowCount(len(stats))
        for row, es in enumerate(stats):
            self._table.setItem(row, 0, QTableWidgetItem(es.extension))
            count_item = QTableWidgetItem(str(es.count))
            count_item.setData(Qt.ItemDataRole.UserRole, es.count)
            count_item.setTextAlignment(Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter)
            self._table.setItem(row, 1, count_item)
            size_item = QTableWidgetItem(format_size(es.total_size))
            size_item.setData(Qt.ItemDataRole.UserRole, es.total_size)
            size_item.setTextAlignment(Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter)
            self._table.setItem(row, 2, size_item)
            pct_item = QTableWidgetItem(f"{es.percentage:.1f}%")
            pct_item.setData(Qt.ItemDataRole.UserRole, es.percentage)
            pct_item.setTextAlignment(Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter)
            self._table.setItem(row, 3, pct_item)
        self._table.setSortingEnabled(True)
        self._table.sortItems(2, Qt.SortOrder.DescendingOrder)
```

- [ ] **Step 2: Commit**

```bash
git add disksense/ui/panels/extension_panel.py
git commit -m "feat(disksense): ExtensionPanel"
```

---

### Task 13: Duplicates Panel

**Files:**
- Create: `disksense/ui/panels/duplicates_panel.py`

- [ ] **Step 1: Créer `disksense/ui/panels/duplicates_panel.py`**

```python
from PyQt6.QtWidgets import (
    QWidget, QVBoxLayout, QTreeWidget, QTreeWidgetItem, QLabel, QHeaderView
)
from PyQt6.QtCore import Qt
from core.models import DuplicateGroup
from i18n import t
from ui.utils import format_size


class DuplicatesPanel(QWidget):
    def __init__(self, parent=None):
        super().__init__(parent)
        layout = QVBoxLayout(self)
        layout.setContentsMargins(0, 0, 0, 0)

        self._tree = QTreeWidget()
        self._tree.setColumnCount(3)
        self._tree.setHeaderLabels([t('col_name'), t('col_size'), t('col_wasted')])
        self._tree.header().setSectionResizeMode(0, QHeaderView.ResizeMode.Stretch)
        self._tree.header().setSectionResizeMode(1, QHeaderView.ResizeMode.ResizeToContents)
        self._tree.header().setSectionResizeMode(2, QHeaderView.ResizeMode.ResizeToContents)
        self._tree.setSelectionBehavior(QTreeWidget.SelectionBehavior.SelectRows)
        layout.addWidget(self._tree)

        self._empty = QLabel(t('no_data'))
        self._empty.setAlignment(Qt.AlignmentFlag.AlignCenter)
        self._empty.setStyleSheet("color: #64748B; font-style: italic;")
        layout.addWidget(self._empty)
        self._empty.hide()

    def load(self, groups: list[DuplicateGroup]) -> None:
        self._tree.clear()
        if not groups:
            self._tree.hide()
            self._empty.show()
            return
        self._tree.show()
        self._empty.hide()
        sorted_groups = sorted(groups, key=lambda g: g.wasted_space, reverse=True)
        for group in sorted_groups:
            label = f"🔁 {len(group.files)} copies · {format_size(group.file_size)} each"
            root_item = QTreeWidgetItem([
                label,
                format_size(group.file_size),
                format_size(group.wasted_space),
            ])
            root_item.setTextAlignment(1, Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter)
            root_item.setTextAlignment(2, Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter)
            for path in group.files:
                child = QTreeWidgetItem([str(path), '', ''])
                child.setForeground(0, root_item.foreground(0))
                root_item.addChild(child)
            self._tree.addTopLevelItem(root_item)
            root_item.setExpanded(True)
```

- [ ] **Step 2: Commit**

```bash
git add disksense/ui/panels/duplicates_panel.py
git commit -m "feat(disksense): DuplicatesPanel"
```

---

### Task 14: Errors Panel

**Files:**
- Create: `disksense/ui/panels/errors_panel.py`

- [ ] **Step 1: Créer `disksense/ui/panels/errors_panel.py`**

```python
from PyQt6.QtWidgets import QWidget, QVBoxLayout, QListWidget, QListWidgetItem, QLabel
from PyQt6.QtCore import Qt
from i18n import t


class ErrorsPanel(QWidget):
    def __init__(self, parent=None):
        super().__init__(parent)
        layout = QVBoxLayout(self)
        layout.setContentsMargins(0, 0, 0, 0)

        self._list = QListWidget()
        self._list.setWordWrap(True)
        layout.addWidget(self._list)

        self._empty = QLabel(t('no_data'))
        self._empty.setAlignment(Qt.AlignmentFlag.AlignCenter)
        self._empty.setStyleSheet("color: #64748B; font-style: italic;")
        layout.addWidget(self._empty)
        self._empty.hide()

    def load(self, errors: list[str]) -> None:
        self._list.clear()
        if not errors:
            self._list.hide()
            self._empty.show()
            return
        self._list.show()
        self._empty.hide()
        for err in errors:
            item = QListWidgetItem(f"⚠ {err}")
            item.setForeground(Qt.GlobalColor.red)
            self._list.addItem(item)
```

- [ ] **Step 2: Commit**

```bash
git add disksense/ui/panels/errors_panel.py
git commit -m "feat(disksense): ErrorsPanel"
```

---

### Task 15: Main Window

**Files:**
- Create: `disksense/ui/main_window.py`

- [ ] **Step 1: Créer `disksense/ui/main_window.py`**

```python
import logging
import os
from pathlib import Path

from PyQt6.QtWidgets import (
    QMainWindow, QWidget, QHBoxLayout, QVBoxLayout,
    QPushButton, QLineEdit, QSplitter, QTabWidget,
    QFileDialog, QStatusBar, QLabel, QSizePolicy
)
from PyQt6.QtCore import Qt

from core.exporter import export_csv, export_json
from i18n import t, init as i18n_init
from ui import themes
from ui.scan_worker import ScanWorker
from ui.utils import format_size
from ui.panels.tree_panel import TreePanel
from ui.panels.filelist_panel import FileListPanel
from ui.panels.extension_panel import ExtensionPanel
from ui.panels.duplicates_panel import DuplicatesPanel
from ui.panels.errors_panel import ErrorsPanel
from ui.panels.details_panel import DetailsPanel

_LOG_DIR = Path.home() / '.disksense'
_LOG_DIR.mkdir(exist_ok=True)
logging.basicConfig(
    filename=str(_LOG_DIR / 'disksense.log'),
    level=logging.INFO,
    format='%(asctime)s %(levelname)s %(message)s',
)


class MainWindow(QMainWindow):
    def __init__(self):
        super().__init__()
        i18n_init()
        self._worker: ScanWorker | None = None
        self._result = None

        self.setWindowTitle(t('app_title'))
        self.resize(1280, 750)
        self.setMinimumSize(900, 500)

        themes.apply(self, 'dark')
        self._build_ui()

    def _build_ui(self) -> None:
        central = QWidget()
        self.setCentralWidget(central)
        root_layout = QVBoxLayout(central)
        root_layout.setContentsMargins(0, 0, 0, 0)
        root_layout.setSpacing(0)

        # --- Toolbar ---
        toolbar = QWidget()
        toolbar.setFixedHeight(44)
        toolbar.setStyleSheet("border-bottom: 1px solid #334155;")
        tb_layout = QHBoxLayout(toolbar)
        tb_layout.setContentsMargins(10, 0, 10, 0)
        tb_layout.setSpacing(6)

        title = QLabel("▣ DiskSense Pro")
        title.setStyleSheet("color: #6366F1; font-weight: bold; font-size: 15px;")
        tb_layout.addWidget(title)

        self._path_input = QLineEdit()
        self._path_input.setPlaceholderText(t('path_placeholder'))
        self._path_input.setSizePolicy(QSizePolicy.Policy.Expanding, QSizePolicy.Policy.Fixed)
        self._path_input.textChanged.connect(self._on_path_changed)
        tb_layout.addWidget(self._path_input)

        self._btn_browse = QPushButton("📂")
        self._btn_browse.setFixedWidth(36)
        self._btn_browse.setToolTip(t('browse'))
        self._btn_browse.clicked.connect(self._browse)
        tb_layout.addWidget(self._btn_browse)

        self._btn_scan = QPushButton(t('scan'))
        self._btn_scan.setEnabled(False)
        self._btn_scan.clicked.connect(self._start_scan)
        tb_layout.addWidget(self._btn_scan)

        self._btn_stop = QPushButton(t('stop'))
        self._btn_stop.setEnabled(False)
        self._btn_stop.clicked.connect(self._stop_scan)
        tb_layout.addWidget(self._btn_stop)

        self._btn_export = QPushButton(t('export'))
        self._btn_export.setEnabled(False)
        self._btn_export.clicked.connect(self._export)
        tb_layout.addWidget(self._btn_export)

        self._btn_theme = QPushButton("☀ " + t('theme'))
        self._btn_theme.clicked.connect(self._toggle_theme)
        tb_layout.addWidget(self._btn_theme)

        root_layout.addWidget(toolbar)

        # --- 3-panel area ---
        splitter = QSplitter(Qt.Orientation.Horizontal)
        splitter.setHandleWidth(4)

        self._tree_panel = TreePanel()
        self._tree_panel.node_selected.connect(self._on_node_selected)
        splitter.addWidget(self._tree_panel)

        tabs = QTabWidget()
        self._filelist_panel = FileListPanel()
        self._extension_panel = ExtensionPanel()
        self._duplicates_panel = DuplicatesPanel()
        self._errors_panel = ErrorsPanel()
        tabs.addTab(self._filelist_panel, t('tab_files'))
        tabs.addTab(self._extension_panel, t('tab_extensions'))
        tabs.addTab(self._duplicates_panel, t('tab_duplicates'))
        tabs.addTab(self._errors_panel, t('tab_errors'))
        splitter.addWidget(tabs)

        self._details_panel = DetailsPanel()
        splitter.addWidget(self._details_panel)

        splitter.setSizes([240, 840, 200])
        root_layout.addWidget(splitter)

        # --- Status bar ---
        self._status_bar = QStatusBar()
        self.setStatusBar(self._status_bar)
        self._status_label = QLabel(t('status_ready'))
        self._counter_label = QLabel('')
        self._counter_label.setAlignment(Qt.AlignmentFlag.AlignRight)
        self._status_bar.addWidget(self._status_label, 1)
        self._status_bar.addPermanentWidget(self._counter_label)

    def _on_path_changed(self, text: str) -> None:
        self._btn_scan.setEnabled(bool(text.strip()) and self._worker is None)

    def _browse(self) -> None:
        path = QFileDialog.getExistingDirectory(self, t('folder_dialog'))
        if path:
            self._path_input.setText(path)

    def _start_scan(self) -> None:
        path = self._path_input.text().strip()
        if not path:
            return
        self._btn_scan.setEnabled(False)
        self._btn_stop.setEnabled(True)
        self._btn_export.setEnabled(False)
        self._status_label.setText(t('status_scanning'))
        self._counter_label.setText('')

        self._worker = ScanWorker(path)
        self._worker.progress.connect(self._on_progress)
        self._worker.finished.connect(self._on_finished)
        self._worker.start()
        logging.info("Scan started: %s", path)

    def _stop_scan(self) -> None:
        if self._worker:
            self._worker.cancel()
        self._btn_stop.setEnabled(False)

    def _on_progress(self, p) -> None:
        if p.is_hashing:
            self._status_label.setText(t('status_hashing'))
        else:
            short = p.current_path[-60:] if len(p.current_path) > 60 else p.current_path
            self._status_label.setText(f"{t('status_scanning')} {short}")
        self._counter_label.setText(
            f"{p.files_scanned:,} files · {p.dirs_scanned:,} dirs · {format_size(p.bytes_scanned)}"
        )

    def _on_finished(self, result) -> None:
        self._result = result
        self._worker = None
        self._btn_scan.setEnabled(bool(self._path_input.text().strip()))
        self._btn_stop.setEnabled(False)
        self._btn_export.setEnabled(True)

        self._tree_panel.load(result.root_node)
        self._filelist_panel.load(result.top_files)
        self._extension_panel.load(result.extension_stats)
        self._duplicates_panel.load(result.duplicate_groups)
        self._errors_panel.load(result.errors)
        self._details_panel.load(None)

        self._status_label.setText(t(
            'status_done',
            duration=result.duration,
            files=result.total_files,
            dirs=result.total_dirs,
            size=format_size(result.total_size),
        ))
        self._counter_label.setText(
            f"{result.total_files:,} files · {result.total_dirs:,} dirs · {format_size(result.total_size)}"
        )
        logging.info(
            "Scan done: %d files, %d dirs, %s in %.1fs",
            result.total_files, result.total_dirs,
            format_size(result.total_size), result.duration,
        )

    def _on_node_selected(self, node) -> None:
        self._details_panel.load(node)

    def _export(self) -> None:
        if not self._result:
            return
        path, selected_filter = QFileDialog.getSaveFileName(
            self, t('export'), '',
            t('export_filter'),
        )
        if not path:
            return
        try:
            if path.endswith('.json'):
                export_json(self._result, path)
            else:
                if not path.endswith('.csv'):
                    path += '.csv'
                export_csv(self._result, path)
            self._status_label.setText(f"Exported → {path}")
            logging.info("Exported to %s", path)
        except Exception as e:
            self._status_label.setText(t('export_error', msg=str(e)))
            logging.error("Export failed: %s", e)

    def _toggle_theme(self) -> None:
        new = 'light' if themes.current() == 'dark' else 'dark'
        themes.apply(self, new)
```

- [ ] **Step 2: Commit**

```bash
git add disksense/ui/main_window.py
git commit -m "feat(disksense): MainWindow"
```

---

### Task 16: README + smoke test

**Files:**
- Create: `disksense/README.md`

- [ ] **Step 1: Installer les dépendances et lancer l'app**

```bash
cd disksense
pip install PyQt6
python main.py
```

Expected: la fenêtre DiskSense Pro s'ouvre

- [ ] **Step 2: Lancer tous les tests**

```bash
cd disksense && python -m pytest tests/ -v
```

Expected: tous les tests `PASSED`

- [ ] **Step 3: Créer `disksense/README.md`**

```markdown
# DiskSense Pro

Analyseur d'espace disque cross-platform (Windows, macOS, Linux).

## Prérequis

- Python 3.10+
- pip

## Installation

```bash
pip install PyQt6
```

## Lancer l'application

```bash
cd disksense
python main.py
```

## Fonctionnalités

- Scan récursif d'un dossier avec barre de progression
- Arbre de dossiers avec tailles
- Top 100 fichiers par taille
- Statistiques par extension
- Détection de fichiers doublons (MD5)
- Log des erreurs d'accès
- Export CSV et JSON
- Thème Dark / Light
- Interface en français ou anglais (détection automatique)

## Tests

```bash
cd disksense
python -m pytest tests/ -v
```
```

- [ ] **Step 4: Commit final**

```bash
git add disksense/README.md
git commit -m "feat(disksense): README + smoke test passed"
```
