# DiskSense Pro — Design Spec
**Date:** 2026-04-04  
**Status:** Approved  
**Stack:** C# · .NET 8 · WPF · MVVM (CommunityToolkit.Mvvm)  
**Target:** Windows 10/11 · EXE portable self-contained · Power users / sysadmins / cybersecurity

---

## 1. Résumé produit

DiskSense Pro est un analyseur d'espace disque professionnel pour Windows, pensé pour les power users, administrateurs système et profils cybersécurité. Il identifie précisément ce qui consomme l'espace disque avec :

- Un scan ultra-rapide NTFS via lecture directe de la MFT (Master File Table)
- Un fallback standard robuste pour FAT32, exFAT, réseau et permissions limitées
- Une interface trilingue (FR/EN auto-détecté), thème sombre/clair
- Une détection des doublons par hash MD5 intégrée au scan
- Des exports CSV, JSON, HTML et un historique local des scans

Il dépasse l'outil de stockage Windows natif en fournissant : tailles cumulées réelles, taille sur disque (vs logique), stats par extension, détection de doublons, gestion explicite des erreurs d'accès, et des actions ciblées sur les gros fichiers/dossiers.

---

## 2. Architecture

### Couches

```
┌─────────────────────────────────────────────┐
│  UI Layer (WPF Views)                       │
│  MainWindow · TreeView · FileListView       │
│  ExtensionView · DuplicatesView · ErrorLog  │
│  TreemapView (V2)                           │
├─────────────────────────────────────────────┤
│  ViewModel Layer (CommunityToolkit.Mvvm)    │
│  MainViewModel · ScanViewModel              │
│  TreeViewModel · FileListViewModel          │
│  ExtensionViewModel · DuplicatesViewModel   │
│  SettingsViewModel                          │
├─────────────────────────────────────────────┤
│  Application Layer                          │
│  ScanOrchestrator · FilterEngine            │
│  ReportExporter · HistoryManager            │
│  SnapshotComparator (V2)                    │
├─────────────────────────────────────────────┤
│  Core Layer (Scan Engine)                   │
│  MftScanner · FallbackScanner               │
│  FileHasher · DuplicateDetector             │
│  SymlinkGuard · ErrorCollector              │
├─────────────────────────────────────────────┤
│  Infrastructure Layer                       │
│  NativeMethods (P/Invoke)                   │
│  AppSettings (JSON) · Logger (Serilog)      │
└─────────────────────────────────────────────┘
```

### Flux de données principal

```
Utilisateur sélectionne un lecteur
  → ScanOrchestrator.StartAsync(path, CancellationToken)
  → Détecte : NTFS + droits admin ? → MftScanner : FallbackScanner
  → Énumère FileSystemEntry[]
  → SymlinkGuard.Check(deviceId, fileIndex) → skip si boucle
  → FileHasher.ComputeAsync() via Parallel.ForEachAsync (CPU/2 threads)
  → DuplicateDetector.Build(entries) → DuplicateGroup[]
  → Construit arbre ScanNode en mémoire
  → IProgress<ScanUpdate> → Dispatcher UI (non bloquant)
  → ScanViewModel.OnScanCompleted()
```

---

## 3. Layout UI

**3 panneaux redimensionnables (GridSplitter) :**

```
┌──────────┬─────────────────────────┬───────────┐
│  Arbre   │  Onglets :              │  Détails  │
│  dossiers│  Top fichiers           │  (fichier │
│  triés   │  Extensions             │   sélect.)│
│  par     │  Doublons               │           │
│  taille  │  Erreurs                │  Actions: │
│  cumulée │  Treemap (V2)           │  Ouvrir   │
│          │                         │  Copier   │
│          │  [🔍 Recherche live]    │  Supprimer│
├──────────┴─────────────────────────┴───────────┤
│  Status bar: taille · fichiers · dossiers · mode scan · durée
└─────────────────────────────────────────────────┘
```

**Éléments fixes :**
- Toolbar : sélecteur de lecteur, boutons Scanner/Stop, sélecteur thème
- Barre de progression avec métriques temps réel (fichiers/sec, dossiers traités)
- Status bar persistante

---

## 4. Modèle de données

```csharp
// Session de scan (métadonnées)
record ScanSession {
    Guid Id;
    DateTime StartedAt;
    TimeSpan Duration;
    string RootPath;
    ScanMode Mode;          // Mft | Fallback
    bool IsAdminMode;
    DiskScanResult Result;
}

// Résultat agrégé
record DiskScanResult {
    long TotalLogicalSize;
    long TotalAllocatedSize;
    long TotalFileCount;
    long TotalDirectoryCount;
    DirectoryNode RootNode;
    List<ExtensionStat> ExtensionStats;
    List<DuplicateGroup> DuplicateGroups;
    List<ScanError> Errors;
}

// Nœud abstrait (fichier ou dossier)
abstract record ScanNode {
    string Name;
    string FullPath;
    long LogicalSize;
    long AllocatedSize;     // clusters × cluster size
    DateTime LastWriteTime;
    FileAttributes Attributes;
    bool IsSymlink;
    bool IsJunction;
}

// Nœud dossier
record DirectoryNode : ScanNode {
    long CumulativeSize;    // somme récursive
    long CumulativeAllocatedSize;
    int FileCount;          // récursif
    int DirectoryCount;     // récursif
    int MaxDepth;
    List<ScanNode> Children;  // triés par CumulativeSize desc
}

// Nœud fichier
record FileNode : ScanNode {
    string? Md5Hash;        // null si non calculé ou erreur
    DateTime CreationTime;
    DateTime LastAccessTime;
    string? Owner;
    bool IsHardLink;
    string? ScanErrorReason;
}

// Statistique par extension
record ExtensionStat {
    string Extension;       // ".mp4", "" pour sans extension
    long TotalSize;
    int FileCount;
    double Percentage;
}

// Groupe de doublons
record DuplicateGroup {
    string Md5Hash;
    long FileSize;
    List<FileNode> Files;
    long WastedSpace;       // FileSize × (Files.Count - 1)
}

// Erreur de scan
record ScanError {
    string Path;
    ScanErrorType Type;     // AccessDenied | PathTooLong | IoError | SymlinkLoop
    string Message;
    DateTime OccurredAt;
}
```

---

## 5. Moteur de scan

### MftScanner (NTFS + admin requis)

- Ouvre le volume avec `CreateFile(@"\\.\C:", GENERIC_READ, FILE_SHARE_READ|WRITE)`
- Appelle `DeviceIoControl(FSCTL_ENUM_USN_DATA)` en boucles de 64 Ko
- Reconstruit l'arbre de fichiers via un dictionnaire `FileReferenceNumber → MftEntry`
- Résout les chemins complets en remontant les `ParentFileReferenceNumber`
- Performance cible : 1-5 secondes pour 1 To, 1-2 millions de fichiers

### FallbackScanner (universel)

- `Directory.EnumerateFileSystemEntries(path, "*", SearchOption.AllDirectories)`
- Préfixe `\\?\` systématique sur tous les chemins (support MAX_PATH = 32 767)
- Attrape `UnauthorizedAccessException`, `IOException`, `PathTooLongException` → `ErrorCollector`
- Gère `FileShare.ReadWrite | FileShare.Delete` pour les fichiers ouverts
- Thread-safe via `Channel<FileSystemEntry>` (producteur/consommateur)

### SymlinkGuard

- Maintient un `HashSet<(ulong VolumeSerialNumber, ulong FileIndex)>`
- Vérification via `GetFileInformationByHandle` (P/Invoke) sur chaque répertoire
- Skip silencieux si déjà visité — enregistre dans `ScanError` avec type `SymlinkLoop`

### FileHasher

- `Parallel.ForEachAsync` avec `MaxDegreeOfParallelism = Environment.ProcessorCount / 2`
- Skip si taille = 0 ou > seuil configurable (défaut 10 Go)
- Skip si fichier déjà unique par taille (pas de doublon possible)
- Hash MD5 via `System.Security.Cryptography.MD5` (streaming, buffer 1 Mo)
- En cas d'erreur d'accès : `FileNode.Md5Hash = null`, erreur loggée

---

## 6. Gestion des erreurs et robustesse

| Situation | Comportement |
|---|---|
| Accès refusé (dossier) | Skip du dossier + `ScanError(AccessDenied)` |
| Accès refusé (fichier pour hash) | `FileNode.Md5Hash = null` + erreur loggée |
| Chemin trop long (> MAX_PATH sans `\\?\`) | Préfixe `\\?\` automatique |
| Lien symbolique / jonction | Guard par `(deviceId, fileIndex)` — jamais de boucle infinie |
| Fichier verrouillé (hash) | Skip hash, continue le scan |
| Erreur I/O | `ScanError(IoError)` + continue |
| Annulation utilisateur | `CancellationToken` propagé à tous les niveaux |
| Crash inattendu | `AppDomain.UnhandledException` → log Serilog + dialog utilisateur |

**Principe :** aucune exception non gérée ne fait planter l'application. Toutes les erreurs sont collectées et affichées dans la vue Erreurs.

---

## 7. Internationalisation

- Ressources dans `Resources/Strings.fr-FR.resx` et `Resources/Strings.en-US.resx`
- Détection auto : `CultureInfo.CurrentUICulture` au démarrage
- Binding XAML via `{x:Static res:Strings.Key}`
- Changement de langue sans redémarrage (V2)

---

## 8. Packaging et déploiement

```
dotnet publish -c Release -r win-x64 \
  --self-contained true \
  /p:PublishSingleFile=true \
  /p:EnableCompressionInSingleFile=true \
  /p:IncludeNativeLibrariesForSelfExtract=true
```

- EXE unique (~60-80 Mo), zéro dépendance runtime
- Manifest UAC `requireAdministrator` embarqué → élévation au lancement
- Fichiers de config/log dans `%APPDATA%\DiskSensePro\` (pas dans le dossier de l'EXE)
- Historique des scans : `%APPDATA%\DiskSensePro\history\*.json`

---

## 9. Plan de développement

### MVP (V1) — Base fonctionnelle
- [ ] Solution .NET 8 WPF, structure de projet, MVVM setup
- [ ] FallbackScanner avec gestion erreurs complète
- [ ] Modèles de données (ScanNode, FileNode, DirectoryNode, etc.)
- [ ] ScanOrchestrator (orchestration, progress, annulation)
- [ ] FileHasher + DuplicateDetector (MD5 pendant le scan)
- [ ] MainWindow : 3 panneaux, toolbar, status bar
- [ ] TreeView virtualisé trié par taille cumulée
- [ ] FileListView : top 100 fichiers, DataGrid triable
- [ ] ExtensionView : stats par extension
- [ ] DuplicatesView : groupes de doublons
- [ ] ErrorLogView : liste des erreurs de scan
- [ ] Panneau Détails (taille logique/disque, dates, attributs, actions)
- [ ] Export CSV + JSON
- [ ] Thème sombre/clair (ResourceDictionary)
- [ ] FR/EN auto-détecté (resx)
- [ ] Publish single-file portable

### V2 — Performance et richesse
- [ ] MftScanner NTFS (DeviceIoControl + UAC manifest)
- [ ] Treemap interactif (SkiaSharp ou WPF Canvas)
- [ ] Filtres avancés composables
- [ ] Recherche live dans l'arbre
- [ ] Export HTML avec rapport complet
- [ ] Historique des scans local
- [ ] Menu contextuel enrichi
- [ ] Colonnes configurables
- [ ] Actions nettoyage assisté avec confirmation

### V3 — Outil pro différenciant
- [ ] Comparaison de snapshots (diff visuel)
- [ ] Identification intelligente (anciens fichiers, caches, VM, node_modules)
- [ ] Recherche multi-critères avec sauvegarde de filtres
- [ ] Rapport HTML interactif (graphiques embarqués)
- [ ] Support UNC + lecteurs réseau
- [ ] Architecture plugins (filtres et actions custom)

---

## 10. Dépendances

| Package | Usage | Justification |
|---|---|---|
| `CommunityToolkit.Mvvm` | MVVM (ObservableObject, RelayCommand) | Standard de facto .NET, léger, source generators |
| `Serilog` + `Serilog.Sinks.File` | Logging fichier rotatif | Simple, performant, sans overhead |
| `SkiaSharp` (V2) | Treemap rendering | Performance rendering 2D bien supérieure à WPF natif |
| `System.Text.Json` | Sérialisation JSON | Intégré .NET 8, pas de dépendance externe |

**Pas de** : Entity Framework, ASP.NET, Newtonsoft.Json, MahApps, Syncfusion (trop lourd / licence).

---

## 11. Tests

- Tests unitaires sur : `FallbackScanner`, `FileHasher`, `DuplicateDetector`, `FilterEngine`, `ReportExporter`, `SnapshotComparator`
- Projet de test séparé : `DiskSensePro.Tests` (xUnit)
- Pas de tests UI (complexité disproportionnée pour un MVP)
- Données de test : arborescence simulée en mémoire via interfaces `IFileSystem`

---

*Spec approuvée le 2026-04-04. Prêt pour la phase d'implémentation.*
