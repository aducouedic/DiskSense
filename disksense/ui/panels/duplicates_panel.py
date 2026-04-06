from PyQt6.QtWidgets import (
    QWidget, QVBoxLayout, QTreeWidget, QTreeWidgetItem, QLabel, QHeaderView
)
from PyQt6.QtCore import Qt
from core.models import DuplicateGroup
from i18n import t
from ui.utils import format_size


class DuplicatesPanel(QWidget):
    def __init__(self, parent=None):
        super().__init__(parent)
        layout = QVBoxLayout(self)
        layout.setContentsMargins(0, 0, 0, 0)

        self._tree = QTreeWidget()
        self._tree.setColumnCount(3)
        self._tree.setHeaderLabels([t('col_name'), t('col_size'), t('col_wasted')])
        self._tree.header().setSectionResizeMode(0, QHeaderView.ResizeMode.Stretch)
        self._tree.header().setSectionResizeMode(1, QHeaderView.ResizeMode.ResizeToContents)
        self._tree.header().setSectionResizeMode(2, QHeaderView.ResizeMode.ResizeToContents)
        self._tree.setSelectionBehavior(QTreeWidget.SelectionBehavior.SelectRows)
        layout.addWidget(self._tree)

        self._empty = QLabel(t('no_data'))
        self._empty.setAlignment(Qt.AlignmentFlag.AlignCenter)
        self._empty.setStyleSheet("color: #64748B; font-style: italic;")
        layout.addWidget(self._empty)
        self._empty.hide()

    def load(self, groups: list[DuplicateGroup]) -> None:
        self._tree.clear()
        if not groups:
            self._tree.hide()
            self._empty.show()
            return
        self._tree.show()
        self._empty.hide()
        sorted_groups = sorted(groups, key=lambda g: g.wasted_space, reverse=True)
        for group in sorted_groups:
            label = f"🔁 {len(group.files)} copies · {format_size(group.file_size)} each"
            root_item = QTreeWidgetItem([
                label,
                format_size(group.file_size),
                format_size(group.wasted_space),
            ])
            root_item.setTextAlignment(1, Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter)
            root_item.setTextAlignment(2, Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter)
            for path in group.files:
                child = QTreeWidgetItem([str(path), '', ''])
                child.setForeground(0, root_item.foreground(0))
                root_item.addChild(child)
            self._tree.addTopLevelItem(root_item)
            root_item.setExpanded(True)
