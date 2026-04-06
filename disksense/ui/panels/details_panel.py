from PyQt6.QtWidgets import QWidget, QVBoxLayout, QLabel
from PyQt6.QtCore import Qt
from core.models import ScanNode
from i18n import t
from ui.utils import format_size, format_date


class DetailsPanel(QWidget):
    def __init__(self, parent=None):
        super().__init__(parent)
        self._layout = QVBoxLayout(self)
        self._layout.setContentsMargins(12, 12, 12, 12)
        self._layout.setSpacing(6)

        self._empty_label = QLabel(t('details_empty'))
        self._empty_label.setAlignment(Qt.AlignmentFlag.AlignCenter)
        self._empty_label.setStyleSheet("color: #64748B; font-style: italic;")
        self._layout.addWidget(self._empty_label)

        self._content = QWidget()
        self._content_layout = QVBoxLayout(self._content)
        self._content_layout.setSpacing(4)
        self._content_layout.setContentsMargins(0, 0, 0, 0)
        self._layout.addWidget(self._content)
        self._content.hide()

        self._labels: dict[str, QLabel] = {}
        for key in ('details_name', 'details_type', 'details_size',
                    'details_on_disk', 'details_path', 'details_modified'):
            lbl = QLabel(t(key))
            lbl.setStyleSheet("color: #94A3B8; font-size: 10px; font-weight: bold;")
            val = QLabel()
            val.setWordWrap(True)
            val.setTextInteractionFlags(Qt.TextInteractionFlag.TextSelectableByMouse)
            self._content_layout.addWidget(lbl)
            self._content_layout.addWidget(val)
            self._labels[key] = val

        self._content_layout.addStretch()
        self._layout.addStretch()

    def load(self, node: ScanNode | None) -> None:
        if node is None:
            self._empty_label.show()
            self._content.hide()
            return
        self._empty_label.hide()
        self._content.show()
        self._labels['details_name'].setText(node.name)
        self._labels['details_type'].setText(
            t('type_folder') if node.is_dir else t('type_file')
        )
        self._labels['details_size'].setText(format_size(node.logical_size))
        self._labels['details_on_disk'].setText(format_size(node.allocated_size))
        self._labels['details_path'].setText(str(node.path))
        self._labels['details_modified'].setText(format_date(node.modified))
