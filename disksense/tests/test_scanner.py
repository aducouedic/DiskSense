import threading
from pathlib import Path
import pytest
from core.scanner import scan
from core.models import ScanResult


@pytest.fixture
def sample_tree(tmp_path):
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
    flag.set()
    result = scan(str(sample_tree), cancel_flag=flag)
    assert result is not None

def test_scan_duration_positive(sample_tree):
    result = scan(str(sample_tree))
    assert result.duration > 0
