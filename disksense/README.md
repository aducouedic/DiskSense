# DiskSense Pro

Analyseur d'espace disque cross-platform (Windows, macOS, Linux).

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

## Fonctionnalités

- Scan récursif d'un dossier avec barre de progression
- Arbre de dossiers avec tailles
- Top 100 fichiers par taille
- Statistiques par extension
- Détection de fichiers doublons (MD5)
- Log des erreurs d'accès
- Export CSV et JSON
- Thème Dark / Light
- Interface en français ou anglais (détection automatique)

## Tests

```bash
cd disksense
python -m pytest tests/ -v
```
