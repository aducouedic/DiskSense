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
