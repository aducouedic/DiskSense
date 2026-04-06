from PyQt6.QtWidgets import QWidget, QVBoxLayout, QListWidget, QListWidgetItem, QLabel
from PyQt6.QtCore import Qt
from i18n import t


class ErrorsPanel(QWidget):
    def __init__(self, parent=None):
        super().__init__(parent)
        layout = QVBoxLayout(self)
        layout.setContentsMargins(0, 0, 0, 0)

        self._list = QListWidget()
        self._list.setWordWrap(True)
        layout.addWidget(self._list)

        self._empty = QLabel(t('no_data'))
        self._empty.setAlignment(Qt.AlignmentFlag.AlignCenter)
        self._empty.setStyleSheet("color: #64748B; font-style: italic;")
        layout.addWidget(self._empty)
        self._empty.hide()

    def load(self, errors: list[str]) -> None:
        self._list.clear()
        if not errors:
            self._list.hide()
            self._empty.show()
            return
        self._list.show()
        self._empty.hide()
        for err in errors:
            item = QListWidgetItem(f"⚠ {err}")
            item.setForeground(Qt.GlobalColor.red)
            self._list.addItem(item)
