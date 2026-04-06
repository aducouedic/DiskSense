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
