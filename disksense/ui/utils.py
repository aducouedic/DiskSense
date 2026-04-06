import datetime


def format_size(size: int) -> str:
    if size < 1024:
        return f"{size} B"
    elif size < 1024 ** 2:
        return f"{size / 1024:.1f} KB"
    elif size < 1024 ** 3:
        return f"{size / 1024 ** 2:.1f} MB"
    elif size < 1024 ** 4:
        return f"{size / 1024 ** 3:.1f} GB"
    else:
        return f"{size / 1024 ** 4:.1f} TB"


def format_date(timestamp: float) -> str:
    if timestamp == 0:
        return '—'
    try:
        return datetime.datetime.fromtimestamp(timestamp).strftime('%Y-%m-%d %H:%M')
    except (OSError, OverflowError):
        return '—'
