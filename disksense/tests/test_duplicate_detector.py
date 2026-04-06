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
    assert len(groups) == 2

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
