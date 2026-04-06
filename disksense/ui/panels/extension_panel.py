from PyQt6.QtWidgets import (
    QWidget, QVBoxLayout, QTableWidget, QTableWidgetItem, QLabel, QHeaderView
)
from PyQt6.QtCore import Qt
from core.models import ExtensionStat
from i18n import t
from ui.utils import format_size


class NumericItem(QTableWidgetItem):
    def __lt__(self, other):
        self_val = self.data(Qt.ItemDataRole.UserRole)
        other_val = other.data(Qt.ItemDataRole.UserRole)
        if self_val is not None and other_val is not None:
            return self_val < other_val
        return super().__lt__(other)


class ExtensionPanel(QWidget):
    def __init__(self, parent=None):
        super().__init__(parent)
        layout = QVBoxLayout(self)
        layout.setContentsMargins(0, 0, 0, 0)

        self._table = QTableWidget(0, 4)
        self._table.setHorizontalHeaderLabels([
            t('col_extension'), t('col_count'), t('col_total_size'), t('col_percent')
        ])
        self._table.horizontalHeader().setSectionResizeMode(0, QHeaderView.ResizeMode.ResizeToContents)
        self._table.horizontalHeader().setSectionResizeMode(1, QHeaderView.ResizeMode.ResizeToContents)
        self._table.horizontalHeader().setSectionResizeMode(2, QHeaderView.ResizeMode.Stretch)
        self._table.horizontalHeader().setSectionResizeMode(3, QHeaderView.ResizeMode.ResizeToContents)
        self._table.setSelectionBehavior(QTableWidget.SelectionBehavior.SelectRows)
        self._table.setEditTriggers(QTableWidget.EditTrigger.NoEditTriggers)
        self._table.setSortingEnabled(True)
        self._table.verticalHeader().setVisible(False)
        layout.addWidget(self._table)

        self._empty = QLabel(t('no_data'))
        self._empty.setAlignment(Qt.AlignmentFlag.AlignCenter)
        self._empty.setStyleSheet("color: #64748B; font-style: italic;")
        layout.addWidget(self._empty)
        self._empty.hide()

    def load(self, stats: list[ExtensionStat]) -> None:
        self._table.setSortingEnabled(False)
        self._table.setRowCount(0)
        if not stats:
            self._table.hide()
            self._empty.show()
            return
        self._table.show()
        self._empty.hide()
        self._table.setRowCount(len(stats))
        for row, es in enumerate(stats):
            self._table.setItem(row, 0, QTableWidgetItem(es.extension))
            count_item = NumericItem(str(es.count))
            count_item.setData(Qt.ItemDataRole.UserRole, es.count)
            count_item.setTextAlignment(Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter)
            self._table.setItem(row, 1, count_item)
            size_item = NumericItem(format_size(es.total_size))
            size_item.setData(Qt.ItemDataRole.UserRole, es.total_size)
            size_item.setTextAlignment(Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter)
            self._table.setItem(row, 2, size_item)
            pct_item = NumericItem(f"{es.percentage:.1f}%")
            pct_item.setData(Qt.ItemDataRole.UserRole, es.percentage)
            pct_item.setTextAlignment(Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter)
            self._table.setItem(row, 3, pct_item)
        self._table.setSortingEnabled(True)
        self._table.sortItems(2, Qt.SortOrder.DescendingOrder)
