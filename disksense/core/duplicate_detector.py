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
    by_size: dict[int, list[FileEntry]] = defaultdict(list)
    for fe in files:
        by_size[fe.logical_size].append(fe)

    candidates = [group for group in by_size.values() if len(group) > 1]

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
