import locale
from . import fr, en

_LANGS = {'fr': fr.STRINGS, 'en': en.STRINGS}
_current = en.STRINGS


def init():
    """Auto-detect system language, default to English."""
    global _current
    try:
        lang = locale.getdefaultlocale()[0] or ''
        code = lang[:2].lower()
    except Exception:
        code = 'en'
    _current = _LANGS.get(code, en.STRINGS)


def set_language(code: str) -> None:
    global _current
    _current = _LANGS.get(code, en.STRINGS)


def t(key: str, **kwargs) -> str:
    text = _current.get(key, en.STRINGS.get(key, key))
    return text.format(**kwargs) if kwargs else text
