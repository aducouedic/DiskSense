import logging
import platform
import subprocess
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
        path = self._pick_folder_native() or self._pick_folder_qt()
        if path:
            self._path_input.setText(path)

    def _pick_folder_native(self) -> str:
        """Use PowerShell native dialog when running inside WSL2."""
        release = platform.uname().release.lower()
        if 'microsoft' not in release and 'wsl' not in release:
            return ""
        ps = (
            'Add-Type -AssemblyName System.Windows.Forms; '
            '$d = New-Object System.Windows.Forms.FolderBrowserDialog; '
            '$d.RootFolder = [System.Environment+SpecialFolder]::MyComputer; '
            '$d.ShowNewFolderButton = $false; '
            'if ($d.ShowDialog() -eq [System.Windows.Forms.DialogResult]::OK)'
            '{ Write-Output $d.SelectedPath }'
        )
        try:
            res = subprocess.run(
                ['powershell.exe', '-NoProfile', '-Command', ps],
                capture_output=True, text=True, timeout=120
            )
            win_path = res.stdout.strip()
            if not win_path:
                return ""
            wsl = subprocess.run(
                ['wslpath', win_path], capture_output=True, text=True
            )
            return wsl.stdout.strip()
        except Exception:
            return ""

    def _pick_folder_qt(self) -> str:
        return QFileDialog.getExistingDirectory(
            self, t('folder_dialog'), "", QFileDialog.Option(0)
        )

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
        was_cancelled = self._worker.was_cancelled if self._worker else False
        self._result = result
        self._worker = None
        self._btn_scan.setEnabled(bool(self._path_input.text().strip()))
        self._btn_stop.setEnabled(False)

        self._tree_panel.load(result.root_node)
        self._filelist_panel.load(result.top_files)
        self._extension_panel.load(result.extension_stats)
        self._duplicates_panel.load(result.duplicate_groups)
        self._errors_panel.load(result.errors)
        self._details_panel.load(None)

        if was_cancelled:
            self._btn_export.setEnabled(False)
            self._status_label.setText(t('status_cancelled'))
        else:
            self._btn_export.setEnabled(True)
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
            "Scan done: %d files, %d dirs, %s in %.1fs (cancelled=%s)",
            result.total_files, result.total_dirs,
            format_size(result.total_size), result.duration, was_cancelled,
        )

    def _on_node_selected(self, node) -> None:
        self._details_panel.load(node)

    def _export(self) -> None:
        if not self._result:
            return
        path, _ = QFileDialog.getSaveFileName(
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
