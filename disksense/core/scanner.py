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
