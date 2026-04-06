# DiskSense Pro — Réécriture Python/PyQt6

**Date :** 2026-04-06  
**Statut :** Approuvé  

## Contexte

Le projet WPF C# original ne peut pas être distribué facilement (problème de signature de code, Smart App Control Windows). L'objectif est de réécrire l'application en Python + PyQt6 pour qu'elle soit cross-platform (Windows, Mac, Linux), partageable via GitHub, et lancée simplement avec `python main.py`.

## Fonctionnalités

Identiques à la version WPF :

- Scan récursif d'un dossier avec barre de progression
- Arbre de dossiers avec tailles
- Top fichiers par taille
- Statistiques par extension (count, taille totale, pourcentage)
- Détection et affichage des doublons
- Log des erreurs de scan
- Panneau détails pour le nœud sélectionné
- Export CSV et JSON
- Thème Dark / Light
- i18n Français / Anglais

## Architecture

```
disksense/
├── main.py                    # Point d'entrée : python main.py
├── requirements.txt           # PyQt6
├── core/
│   ├── scanner.py             # Scan récursif, calcul tailles, stats extensions
│   ├── duplicate_detector.py  # Détection doublons par hash MD5
│   └── exporter.py            # Export CSV / JSON
├── ui/
│   ├── main_window.py         # Fenêtre principale, toolbar, statusbar
│   ├── panels/
│   │   ├── tree_panel.py      # Arbre de dossiers (QTreeWidget)
│   │   ├── filelist_panel.py  # Top fichiers par taille (QTableWidget)
│   │   ├── extension_panel.py # Stats par extension (QTableWidget)
│   │   ├── duplicates_panel.py# Groupes de doublons (QTableWidget)
│   │   ├── errors_panel.py    # Log erreurs (QListWidget)
│   │   └── details_panel.py   # Détails nœud sélectionné
│   └── themes.py              # Qt stylesheets Dark/Light
└── i18n/
    ├── fr.py                  # Dictionnaire français
    └── en.py                  # Dictionnaire anglais
```

## Disposition de l'interface

3 colonnes + barre d'outils + barre de statut :

- **Barre d'outils (haut)** : logo, champ chemin, boutons Parcourir / Scan / Stop / Export / Thème
- **Colonne gauche** : `TreePanel` — arbre de dossiers avec tailles, sélection met à jour le panneau détails
- **Centre** : `QTabWidget` avec 4 onglets — Top Fichiers, Extensions, Doublons, Erreurs
- **Colonne droite** : `DetailsPanel` — nom, taille logique, taille disque, chemin, date de modification
- **Barre de statut (bas)** : texte de statut + compteurs fichiers/dossiers/taille totale

## Flux de données

1. L'utilisateur sélectionne un dossier et clique "Scan"
2. Un `QThread` lance `scanner.py` avec signaux `progress_updated(ScanProgress)` et `scan_complete(ScanResult)`
3. `progress_updated` met à jour la barre de statut en temps réel
4. `scan_complete` alimente tous les panels : arbre, top fichiers, extensions, doublons
5. La sélection dans le `TreePanel` envoie un signal qui met à jour le `DetailsPanel`

## Décisions techniques

| Sujet | Choix | Raison |
|---|---|---|
| Threading | `QThread` + signaux Qt | Intégration native, pas de race conditions sur l'UI |
| Doublons | Hash MD5 | Suffisant pour usage desktop, simple à implémenter |
| Thèmes | Qt stylesheets (QSS) | Chargement dynamique sans redémarrer |
| i18n | Dictionnaires Python | Pas de dépendance externe, suffisant pour 2 langues |
| Export | `csv` + `json` stdlib | Zéro dépendance supplémentaire |
| Logs | `logging` stdlib → `~/.disksense/disksense.log` | Simple, cross-platform |

## Gestion des erreurs

- **Dossiers inaccessibles** : catchés silencieusement, ajoutés à l'onglet Erreurs, scan continue
- **Liens symboliques** : ignorés pour éviter les boucles infinies
- **Scan annulé** : flag d'annulation sur le thread, UI réinitialisée proprement
- **Panels vides** : message "Aucun fichier trouvé" affiché
- **Export sans données** : bouton désactivé
- **Chemin invalide** : message dans la status bar

## Setup utilisateur

```bash
pip install PyQt6
python main.py
```

## Hors scope

- Signature de code / distribution sous forme d'installateur
- Synchronisation / sauvegarde de fichiers
- Support de chemins réseau (UNC)
