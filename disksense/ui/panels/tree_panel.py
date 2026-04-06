from PyQt6.QtWidgets import QWidget, QVBoxLayout, QTreeWidget, QTreeWidgetItem, QLabel, QHeaderView
from PyQt6.QtCore import Qt, pyqtSignal
from core.models import ScanNode
from i18n import t
from ui.utils import format_size


class TreePanel(QWidget):
    node_selected = pyqtSignal(object)  # ScanNode | None

    def __init__(self, parent=None):
        super().__init__(parent)
        layout = QVBoxLayout(self)
        layout.setContentsMargins(0, 0, 0, 0)
        layout.setSpacing(0)

        self._tree = QTreeWidget()
        self._tree.setHeaderHidden(True)
        self._tree.setColumnCount(2)
        self._tree.header().setStretchLastSection(False)
        self._tree.header().setSectionResizeMode(0, QHeaderView.ResizeMode.Stretch)
        self._tree.header().setSectionResizeMode(1, QHeaderView.ResizeMode.ResizeToContents)
        self._tree.itemSelectionChanged.connect(self._on_selection)
        layout.addWidget(self._tree)

        self._empty = QLabel(t('no_data'))
        self._empty.setAlignment(Qt.AlignmentFlag.AlignCenter)
        self._empty.setStyleSheet("color: #64748B; font-style: italic;")
        layout.addWidget(self._empty)
        self._empty.hide()

    def load(self, root: ScanNode | None) -> None:
        self._tree.clear()
        if root is None:
            self._tree.hide()
            self._empty.show()
            return
        self._tree.show()
        self._empty.hide()
        item = self._make_item(root)
        self._tree.addTopLevelItem(item)
        item.setExpanded(True)

    def _make_item(self, node: ScanNode) -> QTreeWidgetItem:
        icon = '📁' if node.is_dir else '📄'
        item = QTreeWidgetItem([f"{icon} {node.name}", format_size(node.logical_size)])
        item.setData(0, Qt.ItemDataRole.UserRole, node)
        item.setTextAlignment(1, Qt.AlignmentFlag.AlignRight | Qt.AlignmentFlag.AlignVCenter)
        for child in sorted(node.children, key=lambda n: (-n.is_dir, -n.logical_size)):
            item.addChild(self._make_item(child))
        return item

    def _on_selection(self) -> None:
        items = self._tree.selectedItems()
        if items:
            node = items[0].data(0, Qt.ItemDataRole.UserRole)
            self.node_selected.emit(node)
        else:
            self.node_selected.emit(None)
