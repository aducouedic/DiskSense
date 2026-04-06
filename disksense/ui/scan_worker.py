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
        self._was_cancelled = False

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
        self._was_cancelled = True

    @property
    def was_cancelled(self) -> bool:
        return self._was_cancelled
