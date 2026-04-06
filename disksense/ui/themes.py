DARK = """
QMainWindow, QDialog, QWidget {
    background-color: #0F172A;
    color: #E2E8F0;
    font-size: 13px;
}
QTabWidget::pane {
    border: 1px solid #334155;
    background: #0F172A;
}
QTabBar::tab {
    background: #1E293B;
    color: #94A3B8;
    padding: 6px 16px;
    border: none;
    border-right: 1px solid #334155;
}
QTabBar::tab:selected {
    background: #0F172A;
    color: #E2E8F0;
    border-bottom: 2px solid #6366F1;
}
QTabBar::tab:hover:!selected {
    color: #E2E8F0;
}
QTreeWidget {
    background: #0F172A;
    border: none;
    color: #E2E8F0;
    outline: none;
}
QTreeWidget::item {
    padding: 2px 0;
}
QTreeWidget::item:selected {
    background: #1E293B;
    color: #E2E8F0;
}
QTreeWidget::item:hover {
    background: #1E293B44;
}
QTableWidget, QTableView {
    background: #0F172A;
    border: none;
    color: #E2E8F0;
    gridline-color: #334155;
    outline: none;
    selection-background-color: #1E293B;
}
QTableWidget::item:selected, QTableView::item:selected {
    background: #1E293B;
    color: #E2E8F0;
}
QHeaderView::section {
    background: #1E293B;
    color: #94A3B8;
    border: none;
    border-right: 1px solid #334155;
    border-bottom: 1px solid #334155;
    padding: 4px 8px;
    font-size: 11px;
    font-weight: bold;
}
QScrollBar:vertical {
    background: #1E293B;
    width: 8px;
    border: none;
}
QScrollBar::handle:vertical {
    background: #334155;
    border-radius: 4px;
    min-height: 20px;
}
QScrollBar::add-line:vertical, QScrollBar::sub-line:vertical { height: 0; }
QScrollBar:horizontal {
    background: #1E293B;
    height: 8px;
    border: none;
}
QScrollBar::handle:horizontal {
    background: #334155;
    border-radius: 4px;
}
QScrollBar::add-line:horizontal, QScrollBar::sub-line:horizontal { width: 0; }
QLineEdit {
    background: #1E293B;
    border: 1px solid #334155;
    color: #E2E8F0;
    padding: 5px 10px;
    border-radius: 4px;
    font-size: 13px;
}
QLineEdit:focus {
    border-color: #6366F1;
}
QPushButton {
    background: #6366F1;
    color: white;
    border: none;
    padding: 6px 14px;
    border-radius: 4px;
    font-size: 13px;
    min-width: 60px;
}
QPushButton:hover {
    background: #818CF8;
}
QPushButton:disabled {
    background: #334155;
    color: #64748B;
}
QStatusBar {
    background: #1E293B;
    color: #94A3B8;
    border-top: 1px solid #334155;
    font-size: 11px;
}
QSplitter::handle {
    background: #334155;
}
QLabel {
    color: #E2E8F0;
    background: transparent;
}
"""

LIGHT = """
QMainWindow, QDialog, QWidget {
    background-color: #F8FAFC;
    color: #0F172A;
    font-size: 13px;
}
QTabWidget::pane {
    border: 1px solid #CBD5E1;
    background: #F8FAFC;
}
QTabBar::tab {
    background: #E2E8F0;
    color: #64748B;
    padding: 6px 16px;
    border: none;
    border-right: 1px solid #CBD5E1;
}
QTabBar::tab:selected {
    background: #F8FAFC;
    color: #0F172A;
    border-bottom: 2px solid #6366F1;
}
QTreeWidget {
    background: #F8FAFC;
    border: none;
    color: #0F172A;
    outline: none;
}
QTreeWidget::item:selected {
    background: #E2E8F0;
    color: #0F172A;
}
QTableWidget, QTableView {
    background: #F8FAFC;
    border: none;
    color: #0F172A;
    gridline-color: #CBD5E1;
    outline: none;
    selection-background-color: #E2E8F0;
}
QHeaderView::section {
    background: #E2E8F0;
    color: #64748B;
    border: none;
    border-right: 1px solid #CBD5E1;
    border-bottom: 1px solid #CBD5E1;
    padding: 4px 8px;
    font-size: 11px;
    font-weight: bold;
}
QScrollBar:vertical {
    background: #E2E8F0;
    width: 8px;
    border: none;
}
QScrollBar::handle:vertical {
    background: #CBD5E1;
    border-radius: 4px;
}
QScrollBar::add-line:vertical, QScrollBar::sub-line:vertical { height: 0; }
QScrollBar:horizontal {
    background: #E2E8F0;
    height: 8px;
    border: none;
}
QScrollBar::handle:horizontal {
    background: #CBD5E1;
    border-radius: 4px;
}
QScrollBar::add-line:horizontal, QScrollBar::sub-line:horizontal { width: 0; }
QLineEdit {
    background: white;
    border: 1px solid #CBD5E1;
    color: #0F172A;
    padding: 5px 10px;
    border-radius: 4px;
}
QLineEdit:focus {
    border-color: #6366F1;
}
QPushButton {
    background: #6366F1;
    color: white;
    border: none;
    padding: 6px 14px;
    border-radius: 4px;
    min-width: 60px;
}
QPushButton:hover {
    background: #818CF8;
}
QPushButton:disabled {
    background: #CBD5E1;
    color: #94A3B8;
}
QStatusBar {
    background: #E2E8F0;
    color: #64748B;
    border-top: 1px solid #CBD5E1;
    font-size: 11px;
}
QSplitter::handle {
    background: #CBD5E1;
}
QLabel {
    color: #0F172A;
    background: transparent;
}
"""

_current = 'dark'


def apply(app, name: str) -> None:
    global _current
    _current = name.lower()
    app.setStyleSheet(DARK if _current == 'dark' else LIGHT)


def current() -> str:
    return _current
