import csv
import json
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
