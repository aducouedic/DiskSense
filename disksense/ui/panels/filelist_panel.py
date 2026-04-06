from PyQt6.QtWidgets import (
    QWidget, QVBoxLayout, QTableWidget, QTableWidgetItem, QLabel, QHeaderView
)
from PyQt6.QtCore import Qt
from core.models import FileEntry
from i18n import t
from ui.utils import format_size, format_date


class NumericItem(QTableWidgetItem):
    def __lt__(self, other):
        self_val = self.data(Qt.ItemDataRole.UserRole)
        other_val = other.data(Qt.ItemDataRole.UserRole)
        if self_val is not None and other_val is not None:
            return self_val < other_val
        return super().__lt__(other)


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
            size_item = NumericItem(format_size(fe.logical_size))
            size_item.setData(Qt.ItemDataRole.UserRole, fe.logical_size)
            size_item.setTextAlignment(Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter)
            self._table.setItem(row, 1, size_item)
            disk_item = NumericItem(format_size(fe.allocated_size))
            disk_item.setData(Qt.ItemDataRole.UserRole, fe.allocated_size)
            disk_item.setTextAlignment(Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter)
            self._table.setItem(row, 2, disk_item)
            self._table.setItem(row, 3, QTableWidgetItem(format_date(fe.modified)))
        self._table.setSortingEnabled(True)
        self._table.sortItems(1, Qt.SortOrder.DescendingOrder)
