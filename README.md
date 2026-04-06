# DiskSense Pro

Analyseur d'espace disque cross-platform — Windows, macOS, Linux.

Lancez-le en une commande : `python main.py`

---

## Fonctionnalités

- **Scan récursif** d'un dossier avec barre de progression en temps réel
- **Arbre de dossiers** avec tailles, navigable
- **Top 100 fichiers** les plus lourds
- **Statistiques par extension** (nombre, taille totale, pourcentage)
- **Détection de doublons** par hash MD5
- **Log des erreurs** d'accès (dossiers protégés, liens symboliques)
- **Panneau détails** pour chaque nœud sélectionné
- **Export CSV et JSON**
- **Thème Dark / Light** switchable à la volée
- **Interface bilingue** Français / Anglais (détection automatique)

---

## Prérequis

- Python 3.10+
- pip

## Installation

```bash
pip install PyQt6
```

## Lancer l'application

```bash
cd disksense
python main.py
```

> **Windows (WSL2) :** le sélecteur de dossier ouvre automatiquement l'explorateur Windows natif.

---

## Structure du projet

```
disksense/
├── main.py                     # Point d'entrée
├── requirements.txt
├── core/
│   ├── scanner.py              # Scan récursif
│   ├── duplicate_detector.py   # Détection doublons MD5
│   └── exporter.py             # Export CSV / JSON
├── ui/
│   ├── main_window.py          # Fenêtre principale
│   ├── scan_worker.py          # Thread de scan
│   ├── themes.py               # Thèmes Dark / Light (QSS)
│   ├── utils.py                # Formatage taille / date
│   └── panels/                 # Arbre, liste, extensions, doublons, erreurs, détails
└── i18n/                       # Dictionnaires FR / EN
```

## Tests

```bash
cd disksense
python -m pytest tests/ -v
```

25 tests couvrant le scanner, la détection de doublons et l'export.

---

## Licence

MIT
