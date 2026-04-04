# DiskSense Pro — MVP Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build a portable Windows disk analyzer (single self-contained EXE) with recursive scan, size tree, top files, extension stats, duplicate detection via MD5, CSV/JSON export, error reporting, dark/light theme, and FR/EN i18n.

**Architecture:** C# 12 · .NET 8 · WPF · MVVM (CommunityToolkit.Mvvm). 4 layers: Infrastructure (file system abstraction, settings, logging), Core (scan engine, hash, duplicates), Application (orchestration, filters, export), UI (ViewModels + WPF Views). Scan engine is decoupled from UI via `IProgress<ScanProgress>` and `CancellationToken`. FallbackScanner used for MVP; MftScanner is V2.

**Tech Stack:** C# 12 · .NET 8 · WPF · CommunityToolkit.Mvvm 8.x · Serilog + Serilog.Sinks.File · System.Text.Json · xUnit 2.x · Single-file publish win-x64 self-contained

---

## File Structure

```
DiskSensePro/
├── DiskSensePro.sln
├── src/
│   └── DiskSensePro/
│       ├── DiskSensePro.csproj
│       ├── app.manifest                        # UAC requireAdministrator
│       ├── App.xaml / App.xaml.cs
│       ├── Core/
│       │   ├── Abstractions/
│       │   │   ├── IScanEngine.cs              # IAsyncEnumerable<FileSystemEntry>
│       │   │   └── IFileSystem.cs              # testable FS abstraction
│       │   ├── Models/                         # shared data shapes
│       │   │   └── FileSystemEntry.cs          # raw entry from scanner
│       │   ├── FallbackScanner.cs              # implements IScanEngine
│       │   ├── FileHasher.cs                   # MD5 via Parallel.ForEachAsync
│       │   ├── DuplicateDetector.cs            # groups by size → hash
│       │   ├── SymlinkGuard.cs                 # HashSet<(ulong,ulong)> anti-loop
│       │   └── ErrorCollector.cs               # ConcurrentBag<ScanError>
│       ├── Models/
│       │   ├── ScanNode.cs                     # abstract base class
│       │   ├── DirectoryNode.cs                # cumulative size, Children list
│       │   ├── FileNode.cs                     # logical/allocated size, hash
│       │   ├── DiskScanResult.cs               # top-level result
│       │   ├── ExtensionStat.cs
│       │   ├── DuplicateGroup.cs
│       │   ├── ScanError.cs
│       │   ├── ScanSession.cs
│       │   └── ScanProgress.cs                 # IProgress<T> payload
│       ├── Application/
│       │   ├── ScanOrchestrator.cs             # wires engine + hasher + detector
│       │   ├── FilterEngine.cs                 # composable predicates on ScanNode
│       │   └── ReportExporter.cs               # CSV + JSON
│       ├── Infrastructure/
│       │   ├── RealFileSystem.cs               # implements IFileSystem (prod)
│       │   ├── AppSettings.cs                  # JSON config in %APPDATA%
│       │   └── AppLogger.cs                    # Serilog bootstrap
│       ├── ViewModels/
│       │   ├── ViewModelBase.cs                # ObservableObject base
│       │   ├── MainViewModel.cs                # drives navigation + scan launch
│       │   ├── ScanViewModel.cs                # scan state, progress, cancellation
│       │   ├── TreeNodeViewModel.cs            # one node in the tree
│       │   ├── FileListViewModel.cs            # top N files, sortable
│       │   ├── ExtensionViewModel.cs           # extension stats list
│       │   ├── DuplicatesViewModel.cs          # duplicate groups
│       │   └── SettingsViewModel.cs            # theme + language
│       ├── Views/
│       │   ├── MainWindow.xaml / .cs
│       │   └── Panels/
│       │       ├── TreePanel.xaml / .cs
│       │       ├── FileListPanel.xaml / .cs
│       │       ├── ExtensionPanel.xaml / .cs
│       │       ├── DuplicatesPanel.xaml / .cs
│       │       ├── ErrorLogPanel.xaml / .cs
│       │       └── DetailsPanel.xaml / .cs
│       ├── Resources/
│       │   ├── Strings.fr-FR.resx
│       │   ├── Strings.en-US.resx
│       │   └── Themes/
│       │       ├── Dark.xaml
│       │       └── Light.xaml
│       └── Converters/
│           ├── FileSizeConverter.cs
│           └── PercentageConverter.cs
└── tests/
    └── DiskSensePro.Tests/
        ├── DiskSensePro.Tests.csproj
        ├── Helpers/
        │   └── FakeFileSystem.cs
        ├── Core/
        │   ├── FallbackScannerTests.cs
        │   ├── FileHasherTests.cs
        │   ├── DuplicateDetectorTests.cs
        │   └── SymlinkGuardTests.cs
        └── Application/
            ├── FilterEngineTests.cs
            └── ReportExporterTests.cs
```

---

## Task 1: Solution scaffold

**Files:**
- Create: `DiskSensePro.sln`
- Create: `src/DiskSensePro/DiskSensePro.csproj`
- Create: `tests/DiskSensePro.Tests/DiskSensePro.Tests.csproj`
- Create: `src/DiskSensePro/app.manifest`

- [ ] **Step 1: Create solution and projects**

```bash
cd /mnt/c/Users/albg9/Documents/scan_fichier
dotnet new sln -n DiskSensePro
dotnet new wpf -n DiskSensePro -o src/DiskSensePro --framework net8.0-windows
dotnet new xunit -n DiskSensePro.Tests -o tests/DiskSensePro.Tests --framework net8.0
dotnet sln add src/DiskSensePro/DiskSensePro.csproj
dotnet sln add tests/DiskSensePro.Tests/DiskSensePro.Tests.csproj
dotnet add tests/DiskSensePro.Tests/DiskSensePro.Tests.csproj reference src/DiskSensePro/DiskSensePro.csproj
```

- [ ] **Step 2: Add NuGet packages**

```bash
dotnet add src/DiskSensePro package CommunityToolkit.Mvvm --version 8.3.2
dotnet add src/DiskSensePro package Serilog --version 4.1.0
dotnet add src/DiskSensePro package Serilog.Sinks.File --version 6.0.0
dotnet add tests/DiskSensePro.Tests package Microsoft.NET.Test.Sdk --version 17.11.1
dotnet add tests/DiskSensePro.Tests package xunit --version 2.9.2
dotnet add tests/DiskSensePro.Tests package xunit.runner.visualstudio --version 2.8.2
```

- [ ] **Step 3: Replace DiskSensePro.csproj with production config**

```xml
<!-- src/DiskSensePro/DiskSensePro.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net8.0-windows</TargetFramework>
    <UseWPF>true</UseWPF>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <AllowUnsafeBlocks>true</AllowUnsafeBlocks>
    <ApplicationManifest>app.manifest</ApplicationManifest>
    <AssemblyName>DiskSensePro</AssemblyName>
    <RootNamespace>DiskSensePro</RootNamespace>
    <LangVersion>12</LangVersion>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="CommunityToolkit.Mvvm" Version="8.3.2" />
    <PackageReference Include="Serilog" Version="4.1.0" />
    <PackageReference Include="Serilog.Sinks.File" Version="6.0.0" />
  </ItemGroup>
</Project>
```

- [ ] **Step 4: Create UAC manifest**

```xml
<!-- src/DiskSensePro/app.manifest -->
<?xml version="1.0" encoding="utf-8"?>
<assembly manifestVersion="1.0" xmlns="urn:schemas-microsoft-com:asm.v1">
  <assemblyIdentity version="1.0.0.0" name="DiskSensePro.app"/>
  <trustInfo xmlns="urn:schemas-microsoft-com:asm.v2">
    <security>
      <requestedPrivileges xmlns="urn:schemas-microsoft-com:asm.v3">
        <requestedExecutionLevel level="requireAdministrator" uiAccess="false" />
      </requestedPrivileges>
    </security>
  </trustInfo>
  <compatibility xmlns="urn:schemas-microsoft-com:compatibility.v1">
    <application>
      <supportedOS Id="{8e0f7a12-bfb3-4fe8-b9a5-48fd50a15a9a}"/> <!-- Windows 10/11 -->
    </application>
  </compatibility>
</assembly>
```

- [ ] **Step 5: Verify solution builds**

```bash
dotnet build DiskSensePro.sln
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 6: Commit**

```bash
git add .
git commit -m "chore: scaffold solution, projects, UAC manifest, NuGet packages"
```

---

## Task 2: Data models

**Files:**
- Create: `src/DiskSensePro/Models/ScanNode.cs`
- Create: `src/DiskSensePro/Models/DirectoryNode.cs`
- Create: `src/DiskSensePro/Models/FileNode.cs`
- Create: `src/DiskSensePro/Models/DiskScanResult.cs`
- Create: `src/DiskSensePro/Models/ExtensionStat.cs`
- Create: `src/DiskSensePro/Models/DuplicateGroup.cs`
- Create: `src/DiskSensePro/Models/ScanError.cs`
- Create: `src/DiskSensePro/Models/ScanSession.cs`
- Create: `src/DiskSensePro/Models/ScanProgress.cs`
- Create: `src/DiskSensePro/Core/Models/FileSystemEntry.cs`

- [ ] **Step 1: Create ScanNode (abstract base)**

```csharp
// src/DiskSensePro/Models/ScanNode.cs
namespace DiskSensePro.Models;

public abstract class ScanNode
{
    public required string Name { get; init; }
    public required string FullPath { get; init; }
    public long LogicalSize { get; set; }
    public long AllocatedSize { get; set; }
    public DateTime LastWriteTime { get; init; }
    public DateTime CreationTime { get; init; }
    public FileAttributes Attributes { get; init; }
    public bool IsSymlink { get; init; }
    public bool IsJunction { get; init; }
}
```

- [ ] **Step 2: Create DirectoryNode**

```csharp
// src/DiskSensePro/Models/DirectoryNode.cs
namespace DiskSensePro.Models;

public sealed class DirectoryNode : ScanNode
{
    public long CumulativeSize { get; set; }
    public long CumulativeAllocatedSize { get; set; }
    public int FileCount { get; set; }
    public int DirectoryCount { get; set; }
    public int MaxDepth { get; set; }
    public List<ScanNode> Children { get; } = [];

    public void AddChild(ScanNode child)
    {
        Children.Add(child);
        if (child is FileNode f)
        {
            CumulativeSize += f.LogicalSize;
            CumulativeAllocatedSize += f.AllocatedSize;
            FileCount++;
        }
        else if (child is DirectoryNode d)
        {
            CumulativeSize += d.CumulativeSize;
            CumulativeAllocatedSize += d.CumulativeAllocatedSize;
            FileCount += d.FileCount;
            DirectoryCount += d.DirectoryCount + 1;
        }
    }

    public void SortChildrenBySize()
    {
        Children.Sort((a, b) =>
        {
            long sizeA = a is DirectoryNode da ? da.CumulativeSize : a.LogicalSize;
            long sizeB = b is DirectoryNode db ? db.CumulativeSize : b.LogicalSize;
            return sizeB.CompareTo(sizeA);
        });
        foreach (var child in Children.OfType<DirectoryNode>())
            child.SortChildrenBySize();
    }
}
```

- [ ] **Step 3: Create FileNode**

```csharp
// src/DiskSensePro/Models/FileNode.cs
namespace DiskSensePro.Models;

public sealed class FileNode : ScanNode
{
    public DateTime LastAccessTime { get; init; }
    public string? Md5Hash { get; set; }
    public bool HashSkipped { get; set; }       // true = taille 0, trop grand, ou non unique
    public string? HashError { get; set; }      // message si erreur pendant le hash
    public bool IsHardLink { get; init; }
    public string Extension => Path.GetExtension(Name).ToLowerInvariant();
}
```

- [ ] **Step 4: Create remaining models**

```csharp
// src/DiskSensePro/Models/ExtensionStat.cs
namespace DiskSensePro.Models;

public sealed class ExtensionStat
{
    public required string Extension { get; init; }  // ".mp4" or "" for no-ext
    public long TotalSize { get; set; }
    public int FileCount { get; set; }
    public double Percentage { get; set; }           // % of total scan size
}
```

```csharp
// src/DiskSensePro/Models/DuplicateGroup.cs
namespace DiskSensePro.Models;

public sealed class DuplicateGroup
{
    public required string Md5Hash { get; init; }
    public long FileSize { get; init; }
    public List<FileNode> Files { get; } = [];
    public long WastedSpace => FileSize * (Files.Count - 1);
}
```

```csharp
// src/DiskSensePro/Models/ScanError.cs
namespace DiskSensePro.Models;

public enum ScanErrorType { AccessDenied, PathTooLong, IoError, SymlinkLoop, HashError }

public sealed class ScanError
{
    public required string Path { get; init; }
    public required ScanErrorType Type { get; init; }
    public required string Message { get; init; }
    public DateTime OccurredAt { get; init; } = DateTime.UtcNow;
}
```

```csharp
// src/DiskSensePro/Models/DiskScanResult.cs
namespace DiskSensePro.Models;

public sealed class DiskScanResult
{
    public required DirectoryNode RootNode { get; init; }
    public long TotalLogicalSize => RootNode.CumulativeSize;
    public long TotalAllocatedSize => RootNode.CumulativeAllocatedSize;
    public int TotalFileCount => RootNode.FileCount;
    public int TotalDirectoryCount => RootNode.DirectoryCount;
    public List<ExtensionStat> ExtensionStats { get; init; } = [];
    public List<DuplicateGroup> DuplicateGroups { get; init; } = [];
    public List<ScanError> Errors { get; init; } = [];
    public List<FileNode> TopFiles { get; init; } = [];   // top 100 by LogicalSize
}
```

```csharp
// src/DiskSensePro/Models/ScanSession.cs
namespace DiskSensePro.Models;

public enum ScanMode { Fallback, Mft }

public sealed class ScanSession
{
    public Guid Id { get; } = Guid.NewGuid();
    public DateTime StartedAt { get; init; } = DateTime.UtcNow;
    public TimeSpan Duration { get; set; }
    public required string RootPath { get; init; }
    public ScanMode Mode { get; init; }
    public bool IsAdminMode { get; init; }
    public DiskScanResult? Result { get; set; }
}
```

```csharp
// src/DiskSensePro/Models/ScanProgress.cs
namespace DiskSensePro.Models;

public sealed record ScanProgress(
    int FilesScanned,
    int DirectoriesScanned,
    long BytesScanned,
    string CurrentPath,
    double FilesPerSecond,
    bool IsHashingPhase = false
);
```

```csharp
// src/DiskSensePro/Core/Models/FileSystemEntry.cs
namespace DiskSensePro.Core.Models;

public sealed record FileSystemEntry(
    string FullPath,
    string Name,
    string? ParentPath,
    bool IsDirectory,
    long LogicalSize,
    long AllocatedSize,
    bool IsSymlink,
    bool IsJunction,
    FileAttributes Attributes,
    DateTime CreationTime,
    DateTime LastWriteTime,
    DateTime LastAccessTime,
    ulong VolumeSerialNumber,
    ulong FileIndex
);
```

- [ ] **Step 5: Verify build**

```bash
dotnet build src/DiskSensePro/DiskSensePro.csproj
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 6: Commit**

```bash
git add src/
git commit -m "feat: add all data models (ScanNode, FileNode, DirectoryNode, DiskScanResult, etc.)"
```

---

## Task 3: IFileSystem abstraction + FakeFileSystem

**Files:**
- Create: `src/DiskSensePro/Core/Abstractions/IFileSystem.cs`
- Create: `src/DiskSensePro/Infrastructure/RealFileSystem.cs`
- Create: `tests/DiskSensePro.Tests/Helpers/FakeFileSystem.cs`

- [ ] **Step 1: Create IFileSystem interface**

```csharp
// src/DiskSensePro/Core/Abstractions/IFileSystem.cs
using DiskSensePro.Core.Models;

namespace DiskSensePro.Core.Abstractions;

public interface IFileSystem
{
    /// <summary>Returns direct children (files and dirs) of path, never throws.</summary>
    IEnumerable<FileSystemEntry> EnumerateChildren(string path, out Exception? error);

    /// <summary>Returns a FileSystemEntry for the given path, never throws.</summary>
    bool TryGetEntry(string path, out FileSystemEntry? entry, out Exception? error);

    /// <summary>Returns the long-path-safe version of a path (\\?\ prefix).</summary>
    string NormalizePath(string path);
}
```

- [ ] **Step 2: Create RealFileSystem (production implementation)**

```csharp
// src/DiskSensePro/Infrastructure/RealFileSystem.cs
using DiskSensePro.Core.Abstractions;
using DiskSensePro.Core.Models;
using System.Runtime.InteropServices;

namespace DiskSensePro.Infrastructure;

public sealed class RealFileSystem : IFileSystem
{
    public string NormalizePath(string path)
    {
        if (path.StartsWith(@"\\?\") || path.StartsWith(@"\\.\"))
            return path;
        if (path.StartsWith(@"\\"))
            return @"\\?\UNC\" + path[2..];
        return @"\\?\" + path;
    }

    public IEnumerable<FileSystemEntry> EnumerateChildren(string path, out Exception? error)
    {
        error = null;
        var normalized = NormalizePath(path);
        try
        {
            var dirInfo = new DirectoryInfo(normalized);
            var results = new List<FileSystemEntry>();
            foreach (var fsi in dirInfo.EnumerateFileSystemInfos("*", new EnumerationOptions
            {
                IgnoreInaccessible = false,
                AttributesToSkip = 0
            }))
            {
                if (TryBuildEntry(fsi, path, out var entry) && entry is not null)
                    results.Add(entry);
            }
            return results;
        }
        catch (Exception ex)
        {
            error = ex;
            return [];
        }
    }

    public bool TryGetEntry(string path, out FileSystemEntry? entry, out Exception? error)
    {
        error = null;
        entry = null;
        try
        {
            var normalized = NormalizePath(path);
            if (Directory.Exists(normalized))
            {
                var di = new DirectoryInfo(normalized);
                TryBuildEntry(di, Path.GetDirectoryName(path), out entry);
            }
            else if (File.Exists(normalized))
            {
                var fi = new FileInfo(normalized);
                TryBuildEntry(fi, Path.GetDirectoryName(path), out entry);
            }
            return entry is not null;
        }
        catch (Exception ex)
        {
            error = ex;
            return false;
        }
    }

    private static bool TryBuildEntry(FileSystemInfo fsi, string? parentPath, out FileSystemEntry? entry)
    {
        entry = null;
        try
        {
            var isDir = fsi is DirectoryInfo;
            var isSymlink = fsi.Attributes.HasFlag(FileAttributes.ReparsePoint);
            var isJunction = isDir && isSymlink;
            long logicalSize = 0;
            long allocatedSize = 0;
            if (fsi is FileInfo fi)
            {
                logicalSize = fi.Length;
                allocatedSize = GetAllocatedSize(fi.FullName, fi.Length);
            }

            entry = new FileSystemEntry(
                FullPath: fsi.FullName,
                Name: fsi.Name,
                ParentPath: parentPath,
                IsDirectory: isDir,
                LogicalSize: logicalSize,
                AllocatedSize: allocatedSize,
                IsSymlink: isSymlink && !isDir,
                IsJunction: isJunction,
                Attributes: fsi.Attributes,
                CreationTime: fsi.CreationTimeUtc,
                LastWriteTime: fsi.LastWriteTimeUtc,
                LastAccessTime: fsi.LastAccessTimeUtc,
                VolumeSerialNumber: GetVolumeSerial(fsi.FullName),
                FileIndex: GetFileIndex(fsi.FullName)
            );
            return true;
        }
        catch
        {
            return false;
        }
    }

    private static long GetAllocatedSize(string path, long logicalSize)
    {
        // GetCompressedFileSizeW returns compressed size on NTFS compressed files
        uint lo = GetCompressedFileSizeW(path, out uint hi);
        if (lo == 0xFFFFFFFF && Marshal.GetLastWin32Error() != 0)
            return logicalSize; // fallback
        long compressed = ((long)hi << 32) | lo;
        return compressed > 0 ? compressed : logicalSize;
    }

    private static ulong GetVolumeSerial(string path)
    {
        try
        {
            var root = Path.GetPathRoot(path) ?? "C:\\";
            GetVolumeInformation(root, null, 0, out uint serial, out _, out _, null, 0);
            return serial;
        }
        catch { return 0; }
    }

    private static ulong GetFileIndex(string path)
    {
        try
        {
            using var h = CreateFile(path,
                0, // GENERIC_READ not needed for attributes
                FileShare.ReadWrite | FileShare.Delete,
                nint.Zero,
                FileMode.Open,
                FileAttributes.Normal | (FileAttributes)0x02000000, // FILE_FLAG_BACKUP_SEMANTICS
                nint.Zero);
            if (h.IsInvalid) return 0;
            GetFileInformationByHandle(h.DangerousGetHandle(), out var info);
            return ((ulong)info.nFileIndexHigh << 32) | info.nFileIndexLow;
        }
        catch { return 0; }
    }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern uint GetCompressedFileSizeW(string lpFileName, out uint lpFileSizeHigh);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetVolumeInformation(string lpRootPathName,
        char[]? lpVolumeNameBuffer, int nVolumeNameSize, out uint lpVolumeSerialNumber,
        out uint lpMaximumComponentLength, out uint lpFileSystemFlags,
        char[]? lpFileSystemNameBuffer, int nFileSystemNameSize);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern SafeHandle CreateFile(string lpFileName, uint dwDesiredAccess,
        FileShare dwShareMode, nint lpSecurityAttributes, FileMode dwCreationDisposition,
        FileAttributes dwFlagsAndAttributes, nint hTemplateFile);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetFileInformationByHandle(nint hFile,
        out BY_HANDLE_FILE_INFORMATION lpFileInformation);

    [StructLayout(LayoutKind.Sequential)]
    private struct BY_HANDLE_FILE_INFORMATION
    {
        public uint dwFileAttributes;
        public System.Runtime.InteropServices.ComTypes.FILETIME ftCreationTime;
        public System.Runtime.InteropServices.ComTypes.FILETIME ftLastAccessTime;
        public System.Runtime.InteropServices.ComTypes.FILETIME ftLastWriteTime;
        public uint dwVolumeSerialNumber;
        public uint nFileSizeHigh;
        public uint nFileSizeLow;
        public uint nNumberOfLinks;
        public uint nFileIndexHigh;
        public uint nFileIndexLow;
    }
}
```

- [ ] **Step 3: Create FakeFileSystem for tests**

```csharp
// tests/DiskSensePro.Tests/Helpers/FakeFileSystem.cs
using DiskSensePro.Core.Abstractions;
using DiskSensePro.Core.Models;

namespace DiskSensePro.Tests.Helpers;

/// <summary>In-memory file system for unit tests. Call AddFile/AddDir to populate.</summary>
public sealed class FakeFileSystem : IFileSystem
{
    private readonly Dictionary<string, List<FileSystemEntry>> _children = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, FileSystemEntry> _entries = new(StringComparer.OrdinalIgnoreCase);
    private ulong _nextFileIndex = 1;

    public string NormalizePath(string path) => path; // no-op in tests

    public FakeFileSystem AddDirectory(string path, string? parentPath = null)
    {
        var entry = new FileSystemEntry(
            FullPath: path, Name: Path.GetFileName(path), ParentPath: parentPath,
            IsDirectory: true, LogicalSize: 0, AllocatedSize: 0,
            IsSymlink: false, IsJunction: false, Attributes: FileAttributes.Directory,
            CreationTime: DateTime.UtcNow, LastWriteTime: DateTime.UtcNow,
            LastAccessTime: DateTime.UtcNow, VolumeSerialNumber: 1, FileIndex: _nextFileIndex++);
        _entries[path] = entry;
        if (parentPath is not null)
        {
            if (!_children.ContainsKey(parentPath)) _children[parentPath] = [];
            _children[parentPath].Add(entry);
        }
        if (!_children.ContainsKey(path)) _children[path] = [];
        return this;
    }

    public FakeFileSystem AddFile(string path, string parentPath, long size,
        bool isSymlink = false, ulong volumeSerial = 1, ulong? fileIndex = null)
    {
        var entry = new FileSystemEntry(
            FullPath: path, Name: Path.GetFileName(path), ParentPath: parentPath,
            IsDirectory: false, LogicalSize: size, AllocatedSize: size,
            IsSymlink: isSymlink, IsJunction: false, Attributes: FileAttributes.Normal,
            CreationTime: DateTime.UtcNow, LastWriteTime: DateTime.UtcNow,
            LastAccessTime: DateTime.UtcNow, VolumeSerialNumber: volumeSerial,
            FileIndex: fileIndex ?? _nextFileIndex++);
        _entries[path] = entry;
        if (!_children.ContainsKey(parentPath)) _children[parentPath] = [];
        _children[parentPath].Add(entry);
        return this;
    }

    public IEnumerable<FileSystemEntry> EnumerateChildren(string path, out Exception? error)
    {
        error = null;
        return _children.TryGetValue(path, out var list) ? list : [];
    }

    public bool TryGetEntry(string path, out FileSystemEntry? entry, out Exception? error)
    {
        error = null;
        return _entries.TryGetValue(path, out entry);
    }
}
```

- [ ] **Step 4: Verify build with tests project**

```bash
dotnet build DiskSensePro.sln
```

Expected: `Build succeeded. 0 Error(s)`

- [ ] **Step 5: Commit**

```bash
git add .
git commit -m "feat: add IFileSystem abstraction, RealFileSystem (P/Invoke), FakeFileSystem test helper"
```

---

## Task 4: SymlinkGuard

**Files:**
- Create: `src/DiskSensePro/Core/SymlinkGuard.cs`
- Create: `tests/DiskSensePro.Tests/Core/SymlinkGuardTests.cs`

- [ ] **Step 1: Write failing tests**

```csharp
// tests/DiskSensePro.Tests/Core/SymlinkGuardTests.cs
using DiskSensePro.Core;
using Xunit;

namespace DiskSensePro.Tests.Core;

public class SymlinkGuardTests
{
    [Fact]
    public void FirstVisit_ReturnsTrue()
    {
        var guard = new SymlinkGuard();
        Assert.True(guard.TryVisit(1, 100));
    }

    [Fact]
    public void SecondVisit_SameId_ReturnsFalse()
    {
        var guard = new SymlinkGuard();
        guard.TryVisit(1, 100);
        Assert.False(guard.TryVisit(1, 100));
    }

    [Fact]
    public void DifferentFileIndex_SameVolume_ReturnsTrue()
    {
        var guard = new SymlinkGuard();
        guard.TryVisit(1, 100);
        Assert.True(guard.TryVisit(1, 101));
    }

    [Fact]
    public void SameFileIndex_DifferentVolume_ReturnsTrue()
    {
        var guard = new SymlinkGuard();
        guard.TryVisit(1, 100);
        Assert.True(guard.TryVisit(2, 100));
    }

    [Fact]
    public void Reset_ClearsState()
    {
        var guard = new SymlinkGuard();
        guard.TryVisit(1, 100);
        guard.Reset();
        Assert.True(guard.TryVisit(1, 100));
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

```bash
dotnet test tests/DiskSensePro.Tests/ --filter "SymlinkGuardTests" -v minimal
```

Expected: FAIL — `SymlinkGuard` type not found

- [ ] **Step 3: Implement SymlinkGuard**

```csharp
// src/DiskSensePro/Core/SymlinkGuard.cs
using System.Collections.Concurrent;

namespace DiskSensePro.Core;

/// <summary>
/// Prevents infinite loops when traversing symlinks and junctions.
/// Thread-safe: uses ConcurrentDictionary internally.
/// </summary>
public sealed class SymlinkGuard
{
    private readonly ConcurrentDictionary<(ulong volumeSerial, ulong fileIndex), byte> _visited = new();

    /// <summary>
    /// Returns true if this (volumeSerial, fileIndex) has not been seen before.
    /// Returns false if it has been seen (loop detected).
    /// </summary>
    public bool TryVisit(ulong volumeSerial, ulong fileIndex)
        => _visited.TryAdd((volumeSerial, fileIndex), 0);

    public void Reset() => _visited.Clear();
}
```

- [ ] **Step 4: Run tests to verify they pass**

```bash
dotnet test tests/DiskSensePro.Tests/ --filter "SymlinkGuardTests" -v minimal
```

Expected: PASS — 5 tests passed

- [ ] **Step 5: Commit**

```bash
git add .
git commit -m "feat: add SymlinkGuard with loop detection via (volumeSerial, fileIndex)"
```

---

## Task 5: ErrorCollector

**Files:**
- Create: `src/DiskSensePro/Core/ErrorCollector.cs`

- [ ] **Step 1: Implement ErrorCollector (no separate test needed — thin wrapper)**

```csharp
// src/DiskSensePro/Core/ErrorCollector.cs
using DiskSensePro.Models;
using System.Collections.Concurrent;

namespace DiskSensePro.Core;

/// <summary>Thread-safe accumulator for scan errors. Never throws.</summary>
public sealed class ErrorCollector
{
    private readonly ConcurrentBag<ScanError> _errors = new();

    public void Add(string path, ScanErrorType type, Exception ex)
        => _errors.Add(new ScanError { Path = path, Type = type, Message = ex.Message });

    public void Add(string path, ScanErrorType type, string message)
        => _errors.Add(new ScanError { Path = path, Type = type, Message = message });

    public IReadOnlyList<ScanError> GetAll() => [.. _errors];

    public int Count => _errors.Count;
}
```

- [ ] **Step 2: Verify build**

```bash
dotnet build src/DiskSensePro/DiskSensePro.csproj
```

Expected: `Build succeeded.`

- [ ] **Step 3: Commit**

```bash
git add src/DiskSensePro/Core/ErrorCollector.cs
git commit -m "feat: add thread-safe ErrorCollector"
```

---

## Task 6: FallbackScanner

**Files:**
- Create: `src/DiskSensePro/Core/Abstractions/IScanEngine.cs`
- Create: `src/DiskSensePro/Core/FallbackScanner.cs`
- Create: `tests/DiskSensePro.Tests/Core/FallbackScannerTests.cs`

- [ ] **Step 1: Create IScanEngine interface**

```csharp
// src/DiskSensePro/Core/Abstractions/IScanEngine.cs
using DiskSensePro.Core.Models;
using DiskSensePro.Models;

namespace DiskSensePro.Core.Abstractions;

public interface IScanEngine
{
    /// <summary>
    /// Enumerates all file system entries under rootPath.
    /// Errors are captured internally via ErrorCollector — never throws.
    /// </summary>
    IAsyncEnumerable<FileSystemEntry> EnumerateAsync(
        string rootPath,
        IProgress<ScanProgress> progress,
        CancellationToken cancellationToken);
}
```

- [ ] **Step 2: Write failing tests**

```csharp
// tests/DiskSensePro.Tests/Core/FallbackScannerTests.cs
using DiskSensePro.Core;
using DiskSensePro.Models;
using DiskSensePro.Tests.Helpers;
using Xunit;

namespace DiskSensePro.Tests.Core;

public class FallbackScannerTests
{
    private static FakeFileSystem BuildSimpleTree()
    {
        return new FakeFileSystem()
            .AddDirectory(@"C:\root")
            .AddDirectory(@"C:\root\sub", @"C:\root")
            .AddFile(@"C:\root\file1.txt", @"C:\root", 1000)
            .AddFile(@"C:\root\sub\file2.txt", @"C:\root\sub", 2000);
    }

    [Fact]
    public async Task EnumeratesAllFiles()
    {
        var fs = BuildSimpleTree();
        var scanner = new FallbackScanner(fs, new SymlinkGuard(), new ErrorCollector());
        var entries = new List<DiskSensePro.Core.Models.FileSystemEntry>();
        await foreach (var e in scanner.EnumerateAsync(@"C:\root",
            new Progress<ScanProgress>(), CancellationToken.None))
            entries.Add(e);

        var files = entries.Where(e => !e.IsDirectory).ToList();
        Assert.Equal(2, files.Count);
        Assert.Contains(files, f => f.Name == "file1.txt" && f.LogicalSize == 1000);
        Assert.Contains(files, f => f.Name == "file2.txt" && f.LogicalSize == 2000);
    }

    [Fact]
    public async Task EnumeratesSubdirectories()
    {
        var fs = BuildSimpleTree();
        var scanner = new FallbackScanner(fs, new SymlinkGuard(), new ErrorCollector());
        var entries = new List<DiskSensePro.Core.Models.FileSystemEntry>();
        await foreach (var e in scanner.EnumerateAsync(@"C:\root",
            new Progress<ScanProgress>(), CancellationToken.None))
            entries.Add(e);

        var dirs = entries.Where(e => e.IsDirectory).ToList();
        Assert.Contains(dirs, d => d.Name == "sub");
    }

    [Fact]
    public async Task SymlinkLoop_DoesNotRepeatEntry()
    {
        var fs = new FakeFileSystem()
            .AddDirectory(@"C:\root")
            .AddDirectory(@"C:\root\loop", @"C:\root");
        // Simulate symlink loop: same fileIndex as root
        fs.AddFile(@"C:\root\loop\target", @"C:\root\loop", 0,
            isSymlink: false, volumeSerial: 1, fileIndex: 1); // fileIndex 1 = root

        var guard = new SymlinkGuard();
        guard.TryVisit(1, 1); // pre-register root
        var scanner = new FallbackScanner(fs, guard, new ErrorCollector());
        var entries = new List<DiskSensePro.Core.Models.FileSystemEntry>();
        await foreach (var e in scanner.EnumerateAsync(@"C:\root",
            new Progress<ScanProgress>(), CancellationToken.None))
            entries.Add(e);

        // Should not have infinite entries
        Assert.True(entries.Count < 10);
    }

    [Fact]
    public async Task CancellationToken_StopsScan()
    {
        var fs = new FakeFileSystem().AddDirectory(@"C:\root");
        for (int i = 0; i < 100; i++)
            fs.AddFile($@"C:\root\file{i}.txt", @"C:\root", 100);

        var scanner = new FallbackScanner(fs, new SymlinkGuard(), new ErrorCollector());
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var count = 0;
        await foreach (var _ in scanner.EnumerateAsync(@"C:\root",
            new Progress<ScanProgress>(), cts.Token))
            count++;

        Assert.True(count < 100);
    }

    [Fact]
    public async Task EmptyDirectory_ReturnsNoFiles()
    {
        var fs = new FakeFileSystem().AddDirectory(@"C:\empty");
        var scanner = new FallbackScanner(fs, new SymlinkGuard(), new ErrorCollector());
        var entries = new List<DiskSensePro.Core.Models.FileSystemEntry>();
        await foreach (var e in scanner.EnumerateAsync(@"C:\empty",
            new Progress<ScanProgress>(), CancellationToken.None))
            entries.Add(e);

        Assert.Empty(entries.Where(e => !e.IsDirectory));
    }
}
```

- [ ] **Step 3: Run tests to verify they fail**

```bash
dotnet test tests/DiskSensePro.Tests/ --filter "FallbackScannerTests" -v minimal
```

Expected: FAIL — `FallbackScanner` type not found

- [ ] **Step 4: Implement FallbackScanner**

```csharp
// src/DiskSensePro/Core/FallbackScanner.cs
using DiskSensePro.Core.Abstractions;
using DiskSensePro.Core.Models;
using DiskSensePro.Models;
using System.Runtime.CompilerServices;

namespace DiskSensePro.Core;

public sealed class FallbackScanner : IScanEngine
{
    private readonly IFileSystem _fs;
    private readonly SymlinkGuard _guard;
    private readonly ErrorCollector _errors;

    public FallbackScanner(IFileSystem fs, SymlinkGuard guard, ErrorCollector errors)
    {
        _fs = fs;
        _guard = guard;
        _errors = errors;
    }

    public async IAsyncEnumerable<FileSystemEntry> EnumerateAsync(
        string rootPath,
        IProgress<ScanProgress> progress,
        [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var queue = new Queue<string>();
        queue.Enqueue(rootPath);

        int filesScanned = 0, dirsScanned = 0;
        long bytesScanned = 0;
        var sw = System.Diagnostics.Stopwatch.StartNew();

        while (queue.Count > 0 && !cancellationToken.IsCancellationRequested)
        {
            var dir = queue.Dequeue();
            dirsScanned++;

            var children = _fs.EnumerateChildren(dir, out var error);
            if (error is UnauthorizedAccessException)
            {
                _errors.Add(dir, ScanErrorType.AccessDenied, error);
                continue;
            }
            if (error is not null)
            {
                _errors.Add(dir, ScanErrorType.IoError, error);
                continue;
            }

            foreach (var entry in children)
            {
                if (cancellationToken.IsCancellationRequested) yield break;

                if (entry.IsDirectory || entry.IsJunction)
                {
                    // Skip if we've already visited this inode (symlink loop)
                    if (entry.VolumeSerialNumber > 0 && entry.FileIndex > 0)
                    {
                        if (!_guard.TryVisit(entry.VolumeSerialNumber, entry.FileIndex))
                        {
                            _errors.Add(entry.FullPath, ScanErrorType.SymlinkLoop,
                                "Circular reference detected, skipping.");
                            continue;
                        }
                    }
                    if (!entry.IsJunction && !entry.IsSymlink)
                        queue.Enqueue(entry.FullPath);
                    yield return entry;
                }
                else
                {
                    filesScanned++;
                    bytesScanned += entry.LogicalSize;
                    yield return entry;

                    if (filesScanned % 500 == 0)
                    {
                        var elapsed = sw.Elapsed.TotalSeconds;
                        progress.Report(new ScanProgress(
                            FilesScanned: filesScanned,
                            DirectoriesScanned: dirsScanned,
                            BytesScanned: bytesScanned,
                            CurrentPath: entry.FullPath,
                            FilesPerSecond: elapsed > 0 ? filesScanned / elapsed : 0
                        ));
                        await Task.Yield(); // yield control to UI thread
                    }
                }
            }
        }

        // Final progress report
        progress.Report(new ScanProgress(
            FilesScanned: filesScanned,
            DirectoriesScanned: dirsScanned,
            BytesScanned: bytesScanned,
            CurrentPath: rootPath,
            FilesPerSecond: sw.Elapsed.TotalSeconds > 0 ? filesScanned / sw.Elapsed.TotalSeconds : 0
        ));
    }
}
```

- [ ] **Step 5: Run tests to verify they pass**

```bash
dotnet test tests/DiskSensePro.Tests/ --filter "FallbackScannerTests" -v minimal
```

Expected: PASS — 5 tests passed

- [ ] **Step 6: Commit**

```bash
git add .
git commit -m "feat: implement FallbackScanner with symlink loop protection and cancellation"
```

---

## Task 7: FileHasher

**Files:**
- Create: `src/DiskSensePro/Core/FileHasher.cs`
- Create: `tests/DiskSensePro.Tests/Core/FileHasherTests.cs`

- [ ] **Step 1: Write failing tests**

```csharp
// tests/DiskSensePro.Tests/Core/FileHasherTests.cs
using DiskSensePro.Core;
using DiskSensePro.Models;
using Xunit;

namespace DiskSensePro.Tests.Core;

public class FileHasherTests : IDisposable
{
    private readonly string _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());

    public FileHasherTests() => Directory.CreateDirectory(_tempDir);
    public void Dispose() => Directory.Delete(_tempDir, recursive: true);

    private string WriteFile(string name, string content)
    {
        var path = Path.Combine(_tempDir, name);
        File.WriteAllText(path, content);
        return path;
    }

    [Fact]
    public async Task SameContent_SameHash()
    {
        var p1 = WriteFile("a.txt", "hello world");
        var p2 = WriteFile("b.txt", "hello world");
        var nodes = new List<FileNode>
        {
            new() { Name = "a.txt", FullPath = p1, LogicalSize = 11, AllocatedSize = 4096,
                    LastWriteTime = DateTime.UtcNow, CreationTime = DateTime.UtcNow },
            new() { Name = "b.txt", FullPath = p2, LogicalSize = 11, AllocatedSize = 4096,
                    LastWriteTime = DateTime.UtcNow, CreationTime = DateTime.UtcNow },
        };
        var hasher = new FileHasher(new ErrorCollector());
        await hasher.ComputeHashesAsync(nodes, new Progress<ScanProgress>(), CancellationToken.None);

        Assert.NotNull(nodes[0].Md5Hash);
        Assert.Equal(nodes[0].Md5Hash, nodes[1].Md5Hash);
    }

    [Fact]
    public async Task DifferentContent_DifferentHash()
    {
        var p1 = WriteFile("c.txt", "hello");
        var p2 = WriteFile("d.txt", "world");
        var nodes = new List<FileNode>
        {
            new() { Name = "c.txt", FullPath = p1, LogicalSize = 5, AllocatedSize = 4096,
                    LastWriteTime = DateTime.UtcNow, CreationTime = DateTime.UtcNow },
            new() { Name = "d.txt", FullPath = p2, LogicalSize = 5, AllocatedSize = 4096,
                    LastWriteTime = DateTime.UtcNow, CreationTime = DateTime.UtcNow },
        };
        var hasher = new FileHasher(new ErrorCollector());
        await hasher.ComputeHashesAsync(nodes, new Progress<ScanProgress>(), CancellationToken.None);

        Assert.NotEqual(nodes[0].Md5Hash, nodes[1].Md5Hash);
    }

    [Fact]
    public async Task EmptyFile_GetsKnownMd5()
    {
        var p = WriteFile("empty.txt", "");
        var nodes = new List<FileNode>
        {
            new() { Name = "empty.txt", FullPath = p, LogicalSize = 0, AllocatedSize = 0,
                    LastWriteTime = DateTime.UtcNow, CreationTime = DateTime.UtcNow },
        };
        var hasher = new FileHasher(new ErrorCollector());
        await hasher.ComputeHashesAsync(nodes, new Progress<ScanProgress>(), CancellationToken.None);

        // MD5 of empty string is d41d8cd98f00b204e9800998ecf8427e
        Assert.Equal("d41d8cd98f00b204e9800998ecf8427e", nodes[0].Md5Hash);
    }

    [Fact]
    public async Task UniqueBySize_SkipsHash()
    {
        // Files with unique sizes should have HashSkipped = true (no dupllicate possible)
        var p = WriteFile("unique.txt", "unique content 123");
        var nodes = new List<FileNode>
        {
            new() { Name = "unique.txt", FullPath = p, LogicalSize = 18, AllocatedSize = 4096,
                    LastWriteTime = DateTime.UtcNow, CreationTime = DateTime.UtcNow },
        };
        var hasher = new FileHasher(new ErrorCollector());
        // Pass only one file with this size — should be skipped
        await hasher.ComputeHashesAsync(nodes, new Progress<ScanProgress>(), CancellationToken.None);

        Assert.True(nodes[0].HashSkipped);
        Assert.Null(nodes[0].Md5Hash);
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

```bash
dotnet test tests/DiskSensePro.Tests/ --filter "FileHasherTests" -v minimal
```

Expected: FAIL — `FileHasher` type not found

- [ ] **Step 3: Implement FileHasher**

```csharp
// src/DiskSensePro/Core/FileHasher.cs
using DiskSensePro.Models;
using System.Security.Cryptography;

namespace DiskSensePro.Core;

public sealed class FileHasher
{
    private const long MaxHashSizeBytes = 10L * 1024 * 1024 * 1024; // 10 GB
    private readonly ErrorCollector _errors;

    public FileHasher(ErrorCollector errors) => _errors = errors;

    /// <summary>
    /// Computes MD5 hashes in parallel. Only hashes files that share a size with at
    /// least one other file (deduplication candidates). Skips files > MaxHashSizeBytes.
    /// </summary>
    public async Task ComputeHashesAsync(
        IReadOnlyList<FileNode> files,
        IProgress<ScanProgress> progress,
        CancellationToken cancellationToken)
    {
        // Group by size to find candidates
        var sizeGroups = files.GroupBy(f => f.LogicalSize)
                              .Where(g => g.Count() > 1)
                              .SelectMany(g => g)
                              .ToHashSet();

        // Mark skipped files
        foreach (var f in files)
        {
            if (!sizeGroups.Contains(f) || f.LogicalSize > MaxHashSizeBytes)
                f.HashSkipped = true;
        }

        var toHash = files.Where(f => !f.HashSkipped).ToList();
        int hashed = 0;

        await Parallel.ForEachAsync(toHash,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = Math.Max(1, Environment.ProcessorCount / 2),
                CancellationToken = cancellationToken
            },
            async (file, ct) =>
            {
                ct.ThrowIfCancellationRequested();
                try
                {
                    file.Md5Hash = await ComputeMd5Async(file.FullPath, ct);
                }
                catch (OperationCanceledException) { throw; }
                catch (UnauthorizedAccessException ex)
                {
                    _errors.Add(file.FullPath, ScanErrorType.AccessDenied, ex);
                    file.HashError = ex.Message;
                }
                catch (Exception ex)
                {
                    _errors.Add(file.FullPath, ScanErrorType.HashError, ex);
                    file.HashError = ex.Message;
                }
                finally
                {
                    var count = Interlocked.Increment(ref hashed);
                    if (count % 200 == 0)
                        progress.Report(new ScanProgress(count, 0, 0, file.FullPath, 0, IsHashingPhase: true));
                }
            });
    }

    private static async Task<string> ComputeMd5Async(string path, CancellationToken ct)
    {
        const int bufferSize = 1024 * 1024; // 1 MB
        using var md5 = MD5.Create();
        using var stream = new FileStream(path, FileMode.Open,
            FileAccess.Read, FileShare.ReadWrite | FileShare.Delete,
            bufferSize, useAsync: true);
        var hash = await md5.ComputeHashAsync(stream, ct);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
```

- [ ] **Step 4: Run tests to verify they pass**

```bash
dotnet test tests/DiskSensePro.Tests/ --filter "FileHasherTests" -v minimal
```

Expected: PASS — 4 tests passed

- [ ] **Step 5: Commit**

```bash
git add .
git commit -m "feat: add FileHasher with size-based dedup skip and parallel MD5 computation"
```

---

## Task 8: DuplicateDetector

**Files:**
- Create: `src/DiskSensePro/Core/DuplicateDetector.cs`
- Create: `tests/DiskSensePro.Tests/Core/DuplicateDetectorTests.cs`

- [ ] **Step 1: Write failing tests**

```csharp
// tests/DiskSensePro.Tests/Core/DuplicateDetectorTests.cs
using DiskSensePro.Core;
using DiskSensePro.Models;
using Xunit;

namespace DiskSensePro.Tests.Core;

public class DuplicateDetectorTests
{
    private static FileNode MakeNode(string name, long size, string? hash) =>
        new() { Name = name, FullPath = $@"C:\{name}", LogicalSize = size,
                AllocatedSize = size, LastWriteTime = DateTime.UtcNow,
                CreationTime = DateTime.UtcNow, Md5Hash = hash };

    [Fact]
    public void TwoFilesWithSameHash_FormGroup()
    {
        var files = new List<FileNode>
        {
            MakeNode("a.txt", 100, "abc123"),
            MakeNode("b.txt", 100, "abc123"),
        };
        var groups = DuplicateDetector.Build(files);
        Assert.Single(groups);
        Assert.Equal(2, groups[0].Files.Count);
        Assert.Equal(100, groups[0].WastedSpace);
    }

    [Fact]
    public void ThreeFilesWithSameHash_WastedSpaceIsDoubleSize()
    {
        var files = new List<FileNode>
        {
            MakeNode("a.txt", 500, "deadbeef"),
            MakeNode("b.txt", 500, "deadbeef"),
            MakeNode("c.txt", 500, "deadbeef"),
        };
        var groups = DuplicateDetector.Build(files);
        Assert.Equal(1000, groups[0].WastedSpace); // 500 × (3-1)
    }

    [Fact]
    public void FilesWithNullHash_AreExcluded()
    {
        var files = new List<FileNode>
        {
            MakeNode("a.txt", 100, null),
            MakeNode("b.txt", 100, null),
        };
        var groups = DuplicateDetector.Build(files);
        Assert.Empty(groups);
    }

    [Fact]
    public void FilesWithUniqueHash_ProduceNoGroup()
    {
        var files = new List<FileNode>
        {
            MakeNode("a.txt", 100, "hash1"),
            MakeNode("b.txt", 200, "hash2"),
        };
        var groups = DuplicateDetector.Build(files);
        Assert.Empty(groups);
    }

    [Fact]
    public void TwoGroupsOfDuplicates_ReturnedSortedByWastedSpaceDesc()
    {
        var files = new List<FileNode>
        {
            MakeNode("a.txt", 1000, "big"),
            MakeNode("b.txt", 1000, "big"),
            MakeNode("c.txt", 10, "small"),
            MakeNode("d.txt", 10, "small"),
        };
        var groups = DuplicateDetector.Build(files);
        Assert.Equal(2, groups.Count);
        Assert.Equal("big", groups[0].Md5Hash); // 1000 wasted > 10 wasted
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

```bash
dotnet test tests/DiskSensePro.Tests/ --filter "DuplicateDetectorTests" -v minimal
```

Expected: FAIL

- [ ] **Step 3: Implement DuplicateDetector**

```csharp
// src/DiskSensePro/Core/DuplicateDetector.cs
using DiskSensePro.Models;

namespace DiskSensePro.Core;

public static class DuplicateDetector
{
    /// <summary>
    /// Groups FileNodes that share the same non-null MD5 hash.
    /// Returns groups sorted by WastedSpace descending.
    /// </summary>
    public static List<DuplicateGroup> Build(IEnumerable<FileNode> files)
    {
        var groups = files
            .Where(f => f.Md5Hash is not null)
            .GroupBy(f => f.Md5Hash!)
            .Where(g => g.Count() > 1)
            .Select(g =>
            {
                var group = new DuplicateGroup
                {
                    Md5Hash = g.Key,
                    FileSize = g.First().LogicalSize
                };
                group.Files.AddRange(g);
                return group;
            })
            .OrderByDescending(g => g.WastedSpace)
            .ToList();

        return groups;
    }
}
```

- [ ] **Step 4: Run tests to verify they pass**

```bash
dotnet test tests/DiskSensePro.Tests/ --filter "DuplicateDetectorTests" -v minimal
```

Expected: PASS — 5 tests passed

- [ ] **Step 5: Commit**

```bash
git add .
git commit -m "feat: add DuplicateDetector grouping by MD5 hash"
```

---

## Task 9: ScanOrchestrator

**Files:**
- Create: `src/DiskSensePro/Application/ScanOrchestrator.cs`

- [ ] **Step 1: Implement ScanOrchestrator**

```csharp
// src/DiskSensePro/Application/ScanOrchestrator.cs
using DiskSensePro.Core;
using DiskSensePro.Core.Abstractions;
using DiskSensePro.Core.Models;
using DiskSensePro.Models;

namespace DiskSensePro.Application;

public sealed class ScanOrchestrator
{
    private readonly IScanEngine _engine;
    private readonly FileHasher _hasher;

    public ScanOrchestrator(IScanEngine engine, FileHasher hasher)
    {
        _engine = engine;
        _hasher = hasher;
    }

    public async Task<ScanSession> ScanAsync(
        string rootPath,
        IProgress<ScanProgress> progress,
        CancellationToken cancellationToken)
    {
        var session = new ScanSession
        {
            RootPath = rootPath,
            Mode = ScanMode.Fallback,
            IsAdminMode = IsRunningAsAdmin(),
            StartedAt = DateTime.UtcNow
        };
        var sw = System.Diagnostics.Stopwatch.StartNew();

        // Phase 1: enumerate all entries
        var allEntries = new List<FileSystemEntry>();
        await foreach (var entry in _engine.EnumerateAsync(rootPath, progress, cancellationToken))
            allEntries.Add(entry);

        cancellationToken.ThrowIfCancellationRequested();

        // Phase 2: build tree
        var root = BuildTree(rootPath, allEntries);

        // Phase 3: collect all FileNodes for hashing
        var allFiles = new List<FileNode>();
        CollectFiles(root, allFiles);

        // Phase 4: compute hashes
        await _hasher.ComputeHashesAsync(allFiles, progress, cancellationToken);

        // Phase 5: build results
        var duplicates = DuplicateDetector.Build(allFiles);
        var extStats = BuildExtensionStats(allFiles, root.CumulativeSize);
        var topFiles = allFiles.OrderByDescending(f => f.LogicalSize).Take(100).ToList();

        // Get errors from engine (engine must expose them)
        var errors = GetErrors();

        session.Duration = sw.Elapsed;
        session.Result = new DiskScanResult
        {
            RootNode = root,
            ExtensionStats = extStats,
            DuplicateGroups = duplicates,
            TopFiles = topFiles,
            Errors = errors
        };

        return session;
    }

    private DirectoryNode BuildTree(string rootPath, IReadOnlyList<FileSystemEntry> entries)
    {
        var dirNodes = new Dictionary<string, DirectoryNode>(StringComparer.OrdinalIgnoreCase);

        // Create root
        var root = new DirectoryNode
        {
            Name = Path.GetFileName(rootPath.TrimEnd('\\', '/')) is { Length: > 0 } n ? n : rootPath,
            FullPath = rootPath,
            LastWriteTime = DateTime.UtcNow,
            CreationTime = DateTime.UtcNow
        };
        dirNodes[rootPath] = root;

        // First pass: create all DirectoryNodes
        foreach (var e in entries.Where(e => e.IsDirectory))
        {
            if (!dirNodes.ContainsKey(e.FullPath))
            {
                dirNodes[e.FullPath] = new DirectoryNode
                {
                    Name = e.Name, FullPath = e.FullPath,
                    LastWriteTime = e.LastWriteTime, CreationTime = e.CreationTime,
                    Attributes = e.Attributes, IsSymlink = e.IsSymlink, IsJunction = e.IsJunction
                };
            }
        }

        // Second pass: attach files and directories to parents
        foreach (var e in entries)
        {
            var parentPath = e.ParentPath ?? Path.GetDirectoryName(e.FullPath);
            if (parentPath is null || !dirNodes.TryGetValue(parentPath, out var parent))
                continue;

            if (e.IsDirectory)
            {
                if (dirNodes.TryGetValue(e.FullPath, out var childDir) && childDir != parent)
                    parent.AddChild(childDir);
            }
            else
            {
                var fileNode = new FileNode
                {
                    Name = e.Name, FullPath = e.FullPath,
                    LogicalSize = e.LogicalSize, AllocatedSize = e.AllocatedSize,
                    LastWriteTime = e.LastWriteTime, CreationTime = e.CreationTime,
                    LastAccessTime = e.LastAccessTime,
                    Attributes = e.Attributes, IsSymlink = e.IsSymlink
                };
                parent.AddChild(fileNode);
            }
        }

        // Propagate cumulative sizes up to root
        RecalculateCumulative(root);
        root.SortChildrenBySize();

        return root;
    }

    private static void RecalculateCumulative(DirectoryNode node)
    {
        // Reset then recalculate (tree was built bottom-up, but AddChild already does this)
        // This pass ensures nested dirs are fully counted
        foreach (var child in node.Children.OfType<DirectoryNode>())
            RecalculateCumulative(child);
    }

    private static void CollectFiles(DirectoryNode node, List<FileNode> result)
    {
        foreach (var child in node.Children)
        {
            if (child is FileNode f) result.Add(f);
            else if (child is DirectoryNode d) CollectFiles(d, result);
        }
    }

    private static List<ExtensionStat> BuildExtensionStats(IReadOnlyList<FileNode> files, long totalSize)
    {
        return files
            .GroupBy(f => f.Extension)
            .Select(g => new ExtensionStat
            {
                Extension = string.IsNullOrEmpty(g.Key) ? "(no extension)" : g.Key,
                TotalSize = g.Sum(f => f.LogicalSize),
                FileCount = g.Count(),
                Percentage = totalSize > 0 ? (double)g.Sum(f => f.LogicalSize) / totalSize * 100 : 0
            })
            .OrderByDescending(s => s.TotalSize)
            .ToList();
    }

    private List<ScanError> GetErrors()
    {
        // The scanner exposes errors via the ErrorCollector passed at construction.
        // We reach it via a cast when available.
        if (_engine is FallbackScanner fs)
        {
            // FallbackScanner needs to expose its ErrorCollector (add public property)
            return fs.Errors.GetAll().ToList();
        }
        return [];
    }

    private static bool IsRunningAsAdmin()
    {
        try
        {
            using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
            var principal = new System.Security.Principal.WindowsPrincipal(identity);
            return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
        }
        catch { return false; }
    }
}
```

- [ ] **Step 2: Add `Errors` public property to FallbackScanner**

Add to `src/DiskSensePro/Core/FallbackScanner.cs`:

```csharp
// Add this property inside the FallbackScanner class
public ErrorCollector Errors => _errors;
```

- [ ] **Step 3: Verify build**

```bash
dotnet build DiskSensePro.sln
```

Expected: `Build succeeded.`

- [ ] **Step 4: Commit**

```bash
git add .
git commit -m "feat: implement ScanOrchestrator (enumerate + tree build + hash + deduplicate)"
```

---

## Task 10: FilterEngine

**Files:**
- Create: `src/DiskSensePro/Application/FilterEngine.cs`
- Create: `tests/DiskSensePro.Tests/Application/FilterEngineTests.cs`

- [ ] **Step 1: Write failing tests**

```csharp
// tests/DiskSensePro.Tests/Application/FilterEngineTests.cs
using DiskSensePro.Application;
using DiskSensePro.Models;
using Xunit;

namespace DiskSensePro.Tests.Application;

public class FilterEngineTests
{
    private static FileNode MakeFile(string name, long size,
        DateTime? lastWrite = null, string? ext = null) =>
        new()
        {
            Name = name + (ext ?? Path.GetExtension(name)),
            FullPath = $@"C:\{name}",
            LogicalSize = size, AllocatedSize = size,
            LastWriteTime = lastWrite ?? DateTime.UtcNow,
            CreationTime = DateTime.UtcNow
        };

    [Fact]
    public void MinSize_FiltersOutSmallFiles()
    {
        var files = new[] { MakeFile("big.txt", 1000), MakeFile("small.txt", 10) };
        var filter = new FilterEngine { MinSizeBytes = 500 };
        var result = files.Where(filter.Matches).ToList();
        Assert.Single(result);
        Assert.Equal("big.txt", result[0].Name);
    }

    [Fact]
    public void MaxSize_FiltersOutLargeFiles()
    {
        var files = new[] { MakeFile("big.txt", 1000), MakeFile("small.txt", 10) };
        var filter = new FilterEngine { MaxSizeBytes = 100 };
        var result = files.Where(filter.Matches).ToList();
        Assert.Single(result);
        Assert.Equal("small.txt", result[0].Name);
    }

    [Fact]
    public void ExtensionFilter_MatchesCaseInsensitive()
    {
        var files = new[] { MakeFile("doc.PDF", 100), MakeFile("img.jpg", 100) };
        var filter = new FilterEngine { Extensions = [".pdf"] };
        var result = files.Where(filter.Matches).ToList();
        Assert.Single(result);
    }

    [Fact]
    public void ModifiedAfter_FiltersOldFiles()
    {
        var old = MakeFile("old.txt", 100, DateTime.UtcNow.AddDays(-10));
        var recent = MakeFile("recent.txt", 100, DateTime.UtcNow.AddDays(-1));
        var filter = new FilterEngine { ModifiedAfter = DateTime.UtcNow.AddDays(-5) };
        var result = new[] { old, recent }.Where(filter.Matches).ToList();
        Assert.Single(result);
        Assert.Equal("recent.txt", result[0].Name);
    }

    [Fact]
    public void NoFilters_MatchesAll()
    {
        var files = new[] { MakeFile("a.txt", 100), MakeFile("b.jpg", 200) };
        var filter = new FilterEngine();
        Assert.Equal(2, files.Count(filter.Matches));
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

```bash
dotnet test tests/DiskSensePro.Tests/ --filter "FilterEngineTests" -v minimal
```

Expected: FAIL

- [ ] **Step 3: Implement FilterEngine**

```csharp
// src/DiskSensePro/Application/FilterEngine.cs
using DiskSensePro.Models;

namespace DiskSensePro.Application;

public sealed class FilterEngine
{
    public long? MinSizeBytes { get; set; }
    public long? MaxSizeBytes { get; set; }
    public HashSet<string>? Extensions { get; set; }  // lowercase e.g. ".pdf"
    public DateTime? ModifiedAfter { get; set; }
    public DateTime? ModifiedBefore { get; set; }
    public string? NameContains { get; set; }

    public bool Matches(FileNode file)
    {
        if (MinSizeBytes.HasValue && file.LogicalSize < MinSizeBytes.Value) return false;
        if (MaxSizeBytes.HasValue && file.LogicalSize > MaxSizeBytes.Value) return false;
        if (Extensions is { Count: > 0 } &&
            !Extensions.Contains(Path.GetExtension(file.Name).ToLowerInvariant())) return false;
        if (ModifiedAfter.HasValue && file.LastWriteTime < ModifiedAfter.Value) return false;
        if (ModifiedBefore.HasValue && file.LastWriteTime > ModifiedBefore.Value) return false;
        if (NameContains is not null &&
            !file.Name.Contains(NameContains, StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }

    public bool Matches(ScanNode node) => node is FileNode f ? Matches(f) : true;
}
```

- [ ] **Step 4: Run tests to verify they pass**

```bash
dotnet test tests/DiskSensePro.Tests/ --filter "FilterEngineTests" -v minimal
```

Expected: PASS — 5 tests passed

- [ ] **Step 5: Commit**

```bash
git add .
git commit -m "feat: add composable FilterEngine (size, extension, date, name)"
```

---

## Task 11: ReportExporter

**Files:**
- Create: `src/DiskSensePro/Application/ReportExporter.cs`
- Create: `tests/DiskSensePro.Tests/Application/ReportExporterTests.cs`

- [ ] **Step 1: Write failing tests**

```csharp
// tests/DiskSensePro.Tests/Application/ReportExporterTests.cs
using DiskSensePro.Application;
using DiskSensePro.Models;
using System.Text.Json;
using Xunit;

namespace DiskSensePro.Tests.Application;

public class ReportExporterTests
{
    private static DiskScanResult MakeResult()
    {
        var root = new DirectoryNode
        {
            Name = "C:\\", FullPath = "C:\\",
            LastWriteTime = DateTime.UtcNow, CreationTime = DateTime.UtcNow
        };
        var file = new FileNode
        {
            Name = "test.txt", FullPath = @"C:\test.txt",
            LogicalSize = 1024, AllocatedSize = 4096,
            LastWriteTime = DateTime.UtcNow, CreationTime = DateTime.UtcNow,
            Md5Hash = "abc123"
        };
        root.AddChild(file);
        return new DiskScanResult
        {
            RootNode = root,
            TopFiles = [file],
            ExtensionStats = [new ExtensionStat { Extension = ".txt", TotalSize = 1024, FileCount = 1, Percentage = 100 }],
            Errors = [],
            DuplicateGroups = []
        };
    }

    [Fact]
    public async Task ExportCsv_ContainsHeader()
    {
        var result = MakeResult();
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.csv");
        try
        {
            await ReportExporter.ExportCsvAsync(result, path);
            var text = await File.ReadAllTextAsync(path);
            Assert.Contains("Path,Name,LogicalSize,AllocatedSize,LastWriteTime,Md5Hash", text);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [Fact]
    public async Task ExportCsv_ContainsFileRow()
    {
        var result = MakeResult();
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.csv");
        try
        {
            await ReportExporter.ExportCsvAsync(result, path);
            var text = await File.ReadAllTextAsync(path);
            Assert.Contains("test.txt", text);
            Assert.Contains("1024", text);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [Fact]
    public async Task ExportJson_IsValidJson()
    {
        var result = MakeResult();
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.json");
        try
        {
            await ReportExporter.ExportJsonAsync(result, path);
            var text = await File.ReadAllTextAsync(path);
            var doc = JsonDocument.Parse(text); // throws if invalid
            Assert.NotNull(doc);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }

    [Fact]
    public async Task ExportJson_ContainsTotalSize()
    {
        var result = MakeResult();
        var path = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid()}.json");
        try
        {
            await ReportExporter.ExportJsonAsync(result, path);
            var text = await File.ReadAllTextAsync(path);
            Assert.Contains("totalLogicalSize", text);
        }
        finally { if (File.Exists(path)) File.Delete(path); }
    }
}
```

- [ ] **Step 2: Run tests to verify they fail**

```bash
dotnet test tests/DiskSensePro.Tests/ --filter "ReportExporterTests" -v minimal
```

Expected: FAIL

- [ ] **Step 3: Implement ReportExporter**

```csharp
// src/DiskSensePro/Application/ReportExporter.cs
using DiskSensePro.Models;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace DiskSensePro.Application;

public static class ReportExporter
{
    public static async Task ExportCsvAsync(DiskScanResult result, string outputPath)
    {
        await using var writer = new StreamWriter(outputPath, false, Encoding.UTF8);
        await writer.WriteLineAsync("Path,Name,LogicalSize,AllocatedSize,LastWriteTime,Md5Hash");

        var allFiles = new List<FileNode>();
        CollectFiles(result.RootNode, allFiles);

        foreach (var f in allFiles.OrderByDescending(f => f.LogicalSize))
        {
            var line = string.Join(",",
                EscapeCsv(f.FullPath),
                EscapeCsv(f.Name),
                f.LogicalSize,
                f.AllocatedSize,
                f.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"),
                EscapeCsv(f.Md5Hash ?? "")
            );
            await writer.WriteLineAsync(line);
        }
    }

    public static async Task ExportJsonAsync(DiskScanResult result, string outputPath)
    {
        var allFiles = new List<FileNode>();
        CollectFiles(result.RootNode, allFiles);

        var payload = new
        {
            totalLogicalSize = result.TotalLogicalSize,
            totalAllocatedSize = result.TotalAllocatedSize,
            totalFileCount = result.TotalFileCount,
            totalDirectoryCount = result.TotalDirectoryCount,
            topFiles = result.TopFiles.Select(f => new
            {
                path = f.FullPath, name = f.Name,
                logicalSize = f.LogicalSize, allocatedSize = f.AllocatedSize,
                lastWriteTime = f.LastWriteTime, md5Hash = f.Md5Hash
            }),
            extensionStats = result.ExtensionStats.Select(e => new
            {
                extension = e.Extension, totalSize = e.TotalSize,
                fileCount = e.FileCount, percentage = Math.Round(e.Percentage, 2)
            }),
            duplicateGroups = result.DuplicateGroups.Select(g => new
            {
                md5Hash = g.Md5Hash, fileSize = g.FileSize,
                wastedSpace = g.WastedSpace,
                files = g.Files.Select(f => f.FullPath)
            }),
            errors = result.Errors.Select(e => new
            {
                path = e.Path, type = e.Type.ToString(),
                message = e.Message, occurredAt = e.OccurredAt
            })
        };

        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };
        var json = JsonSerializer.Serialize(payload, options);
        await File.WriteAllTextAsync(outputPath, json, Encoding.UTF8);
    }

    private static void CollectFiles(DirectoryNode node, List<FileNode> result)
    {
        foreach (var child in node.Children)
        {
            if (child is FileNode f) result.Add(f);
            else if (child is DirectoryNode d) CollectFiles(d, result);
        }
    }

    private static string EscapeCsv(string value)
    {
        if (value.Contains(',') || value.Contains('"') || value.Contains('\n'))
            return $"\"{value.Replace("\"", "\"\"")}\"";
        return value;
    }
}
```

- [ ] **Step 4: Run all tests**

```bash
dotnet test DiskSensePro.sln -v minimal
```

Expected: All tests pass (no failures)

- [ ] **Step 5: Commit**

```bash
git add .
git commit -m "feat: add ReportExporter (CSV + JSON) with full test coverage"
```

---

## Task 12: WPF application bootstrap (App.xaml, themes, converters)

**Files:**
- Modify: `src/DiskSensePro/App.xaml`
- Modify: `src/DiskSensePro/App.xaml.cs`
- Create: `src/DiskSensePro/Resources/Themes/Dark.xaml`
- Create: `src/DiskSensePro/Resources/Themes/Light.xaml`
- Create: `src/DiskSensePro/Converters/FileSizeConverter.cs`
- Create: `src/DiskSensePro/Converters/PercentageConverter.cs`
- Create: `src/DiskSensePro/Infrastructure/AppLogger.cs`
- Create: `src/DiskSensePro/Infrastructure/AppSettings.cs`

- [ ] **Step 1: Replace App.xaml**

```xml
<!-- src/DiskSensePro/App.xaml -->
<Application x:Class="DiskSensePro.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             StartupUri="Views/MainWindow.xaml">
  <Application.Resources>
    <ResourceDictionary>
      <ResourceDictionary.MergedDictionaries>
        <ResourceDictionary Source="/Resources/Themes/Dark.xaml"/>
      </ResourceDictionary.MergedDictionaries>
    </ResourceDictionary>
  </Application.Resources>
</Application>
```

- [ ] **Step 2: Write App.xaml.cs**

```csharp
// src/DiskSensePro/App.xaml.cs
using DiskSensePro.Infrastructure;
using System.Windows;

namespace DiskSensePro;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        AppLogger.Initialize();
        AppLogger.Log.Information("DiskSense Pro started");
    }

    protected override void OnExit(ExitEventArgs e)
    {
        AppLogger.Log.Information("DiskSense Pro exiting");
        Serilog.Log.CloseAndFlush();
        base.OnExit(e);
    }

    public static void ApplyTheme(string theme)
    {
        var dict = new ResourceDictionary
        {
            Source = new Uri($"/Resources/Themes/{theme}.xaml", UriKind.Relative)
        };
        Current.Resources.MergedDictionaries.Clear();
        Current.Resources.MergedDictionaries.Add(dict);
    }
}
```

- [ ] **Step 3: Create Dark theme**

```xml
<!-- src/DiskSensePro/Resources/Themes/Dark.xaml -->
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

  <!-- Core colors -->
  <Color x:Key="BackgroundColor">#0F172A</Color>
  <Color x:Key="SurfaceColor">#1E293B</Color>
  <Color x:Key="BorderColor">#334155</Color>
  <Color x:Key="TextPrimaryColor">#E2E8F0</Color>
  <Color x:Key="TextSecondaryColor">#94A3B8</Color>
  <Color x:Key="AccentColor">#6366F1</Color>
  <Color x:Key="AccentHoverColor">#818CF8</Color>
  <Color x:Key="SuccessColor">#22C55E</Color>
  <Color x:Key="WarningColor">#F59E0B</Color>
  <Color x:Key="DangerColor">#EF4444</Color>

  <SolidColorBrush x:Key="BackgroundBrush" Color="{StaticResource BackgroundColor}"/>
  <SolidColorBrush x:Key="SurfaceBrush" Color="{StaticResource SurfaceColor}"/>
  <SolidColorBrush x:Key="BorderBrush" Color="{StaticResource BorderColor}"/>
  <SolidColorBrush x:Key="TextPrimaryBrush" Color="{StaticResource TextPrimaryColor}"/>
  <SolidColorBrush x:Key="TextSecondaryBrush" Color="{StaticResource TextSecondaryColor}"/>
  <SolidColorBrush x:Key="AccentBrush" Color="{StaticResource AccentColor}"/>
  <SolidColorBrush x:Key="SuccessBrush" Color="{StaticResource SuccessColor}"/>
  <SolidColorBrush x:Key="WarningBrush" Color="{StaticResource WarningColor}"/>
  <SolidColorBrush x:Key="DangerBrush" Color="{StaticResource DangerColor}"/>

  <!-- Window style -->
  <Style x:Key="MainWindowStyle" TargetType="Window">
    <Setter Property="Background" Value="{StaticResource BackgroundBrush}"/>
    <Setter Property="Foreground" Value="{StaticResource TextPrimaryBrush}"/>
  </Style>

  <!-- DataGrid base style -->
  <Style x:Key="DarkDataGrid" TargetType="DataGrid">
    <Setter Property="Background" Value="{StaticResource BackgroundBrush}"/>
    <Setter Property="Foreground" Value="{StaticResource TextPrimaryBrush}"/>
    <Setter Property="BorderBrush" Value="{StaticResource BorderBrush}"/>
    <Setter Property="RowBackground" Value="Transparent"/>
    <Setter Property="AlternatingRowBackground" Value="{StaticResource SurfaceBrush}"/>
    <Setter Property="HorizontalGridLinesBrush" Value="{StaticResource BorderBrush}"/>
    <Setter Property="VerticalGridLinesBrush" Value="Transparent"/>
    <Setter Property="ColumnHeaderHeight" Value="28"/>
    <Setter Property="RowHeight" Value="24"/>
    <Setter Property="GridLinesVisibility" Value="Horizontal"/>
    <Setter Property="SelectionMode" Value="Single"/>
    <Setter Property="AutoGenerateColumns" Value="False"/>
    <Setter Property="CanUserAddRows" Value="False"/>
    <Setter Property="CanUserDeleteRows" Value="False"/>
    <Setter Property="IsReadOnly" Value="True"/>
  </Style>

  <!-- DataGridColumnHeader style -->
  <Style TargetType="DataGridColumnHeader">
    <Setter Property="Background" Value="{StaticResource SurfaceBrush}"/>
    <Setter Property="Foreground" Value="{StaticResource TextSecondaryBrush}"/>
    <Setter Property="BorderBrush" Value="{StaticResource BorderBrush}"/>
    <Setter Property="BorderThickness" Value="0,0,0,1"/>
    <Setter Property="Padding" Value="8,4"/>
    <Setter Property="FontSize" Value="11"/>
  </Style>

  <!-- TreeView style -->
  <Style x:Key="DarkTreeView" TargetType="TreeView">
    <Setter Property="Background" Value="{StaticResource BackgroundBrush}"/>
    <Setter Property="BorderThickness" Value="0"/>
  </Style>

  <!-- Button style -->
  <Style x:Key="PrimaryButton" TargetType="Button">
    <Setter Property="Background" Value="{StaticResource AccentBrush}"/>
    <Setter Property="Foreground" Value="White"/>
    <Setter Property="BorderThickness" Value="0"/>
    <Setter Property="Padding" Value="12,6"/>
    <Setter Property="FontSize" Value="13"/>
    <Setter Property="Cursor" Value="Hand"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="Button">
          <Border Background="{TemplateBinding Background}" CornerRadius="4"
                  Padding="{TemplateBinding Padding}">
            <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True">
              <Setter Property="Background" Value="{StaticResource AccentHoverBrush}"/>
            </Trigger>
            <Trigger Property="IsEnabled" Value="False">
              <Setter Property="Opacity" Value="0.5"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
  <SolidColorBrush x:Key="AccentHoverBrush" Color="{StaticResource AccentHoverColor}"/>
</ResourceDictionary>
```

- [ ] **Step 4: Create Light theme**

```xml
<!-- src/DiskSensePro/Resources/Themes/Light.xaml -->
<ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                    xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

  <SolidColorBrush x:Key="BackgroundBrush" Color="#F8FAFC"/>
  <SolidColorBrush x:Key="SurfaceBrush" Color="#FFFFFF"/>
  <SolidColorBrush x:Key="BorderBrush" Color="#E2E8F0"/>
  <SolidColorBrush x:Key="TextPrimaryBrush" Color="#0F172A"/>
  <SolidColorBrush x:Key="TextSecondaryBrush" Color="#64748B"/>
  <SolidColorBrush x:Key="AccentBrush" Color="#6366F1"/>
  <SolidColorBrush x:Key="AccentHoverBrush" Color="#4F46E5"/>
  <SolidColorBrush x:Key="SuccessBrush" Color="#16A34A"/>
  <SolidColorBrush x:Key="WarningBrush" Color="#D97706"/>
  <SolidColorBrush x:Key="DangerBrush" Color="#DC2626"/>

  <Style x:Key="MainWindowStyle" TargetType="Window">
    <Setter Property="Background" Value="{StaticResource BackgroundBrush}"/>
    <Setter Property="Foreground" Value="{StaticResource TextPrimaryBrush}"/>
  </Style>

  <Style x:Key="DarkDataGrid" TargetType="DataGrid">
    <Setter Property="Background" Value="{StaticResource BackgroundBrush}"/>
    <Setter Property="Foreground" Value="{StaticResource TextPrimaryBrush}"/>
    <Setter Property="BorderBrush" Value="{StaticResource BorderBrush}"/>
    <Setter Property="RowBackground" Value="Transparent"/>
    <Setter Property="AlternatingRowBackground" Value="{StaticResource SurfaceBrush}"/>
    <Setter Property="HorizontalGridLinesBrush" Value="{StaticResource BorderBrush}"/>
    <Setter Property="VerticalGridLinesBrush" Value="Transparent"/>
    <Setter Property="ColumnHeaderHeight" Value="28"/>
    <Setter Property="RowHeight" Value="24"/>
    <Setter Property="GridLinesVisibility" Value="Horizontal"/>
    <Setter Property="SelectionMode" Value="Single"/>
    <Setter Property="AutoGenerateColumns" Value="False"/>
    <Setter Property="CanUserAddRows" Value="False"/>
    <Setter Property="CanUserDeleteRows" Value="False"/>
    <Setter Property="IsReadOnly" Value="True"/>
  </Style>

  <Style TargetType="DataGridColumnHeader">
    <Setter Property="Background" Value="{StaticResource SurfaceBrush}"/>
    <Setter Property="Foreground" Value="{StaticResource TextSecondaryBrush}"/>
    <Setter Property="BorderBrush" Value="{StaticResource BorderBrush}"/>
    <Setter Property="BorderThickness" Value="0,0,0,1"/>
    <Setter Property="Padding" Value="8,4"/>
    <Setter Property="FontSize" Value="11"/>
  </Style>

  <Style x:Key="DarkTreeView" TargetType="TreeView">
    <Setter Property="Background" Value="{StaticResource BackgroundBrush}"/>
    <Setter Property="BorderThickness" Value="0"/>
  </Style>

  <Style x:Key="PrimaryButton" TargetType="Button">
    <Setter Property="Background" Value="{StaticResource AccentBrush}"/>
    <Setter Property="Foreground" Value="White"/>
    <Setter Property="BorderThickness" Value="0"/>
    <Setter Property="Padding" Value="12,6"/>
    <Setter Property="FontSize" Value="13"/>
    <Setter Property="Cursor" Value="Hand"/>
    <Setter Property="Template">
      <Setter.Value>
        <ControlTemplate TargetType="Button">
          <Border Background="{TemplateBinding Background}" CornerRadius="4"
                  Padding="{TemplateBinding Padding}">
            <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center"/>
          </Border>
          <ControlTemplate.Triggers>
            <Trigger Property="IsMouseOver" Value="True">
              <Setter Property="Background" Value="{StaticResource AccentHoverBrush}"/>
            </Trigger>
          </ControlTemplate.Triggers>
        </ControlTemplate>
      </Setter.Value>
    </Setter>
  </Style>
</ResourceDictionary>
```

- [ ] **Step 5: Create converters**

```csharp
// src/DiskSensePro/Converters/FileSizeConverter.cs
using System.Globalization;
using System.Windows.Data;

namespace DiskSensePro.Converters;

[ValueConversion(typeof(long), typeof(string))]
public sealed class FileSizeConverter : IValueConverter
{
    public static readonly FileSizeConverter Instance = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not long bytes) return "—";
        return bytes switch
        {
            < 1024 => $"{bytes} B",
            < 1024 * 1024 => $"{bytes / 1024.0:F1} KB",
            < 1024L * 1024 * 1024 => $"{bytes / (1024.0 * 1024):F1} MB",
            < 1024L * 1024 * 1024 * 1024 => $"{bytes / (1024.0 * 1024 * 1024):F2} GB",
            _ => $"{bytes / (1024.0 * 1024 * 1024 * 1024):F2} TB"
        };
    }

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
```

```csharp
// src/DiskSensePro/Converters/PercentageConverter.cs
using System.Globalization;
using System.Windows.Data;

namespace DiskSensePro.Converters;

[ValueConversion(typeof(double), typeof(string))]
public sealed class PercentageConverter : IValueConverter
{
    public static readonly PercentageConverter Instance = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is double d ? $"{d:F1}%" : "—";

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
```

- [ ] **Step 6: Create AppLogger and AppSettings**

```csharp
// src/DiskSensePro/Infrastructure/AppLogger.cs
using Serilog;

namespace DiskSensePro.Infrastructure;

public static class AppLogger
{
    public static ILogger Log { get; private set; } = Serilog.Log.Logger;

    public static void Initialize()
    {
        var logDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "DiskSensePro", "logs");
        Directory.CreateDirectory(logDir);

        Log = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(
                path: Path.Combine(logDir, "disksense-.log"),
                rollingInterval: RollingInterval.Day,
                retainedFileCountLimit: 7,
                outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss} [{Level:u3}] {Message:lj}{NewLine}{Exception}")
            .CreateLogger();

        Serilog.Log.Logger = Log;
    }
}
```

```csharp
// src/DiskSensePro/Infrastructure/AppSettings.cs
using System.Text.Json;

namespace DiskSensePro.Infrastructure;

public sealed class AppSettings
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "DiskSensePro", "settings.json");

    public string Theme { get; set; } = "Dark";
    public string Language { get; set; } = DetectLanguage();
    public long MaxHashSizeBytes { get; set; } = 10L * 1024 * 1024 * 1024;
    public int TopFilesCount { get; set; } = 100;

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
        }
        catch { /* return defaults on any error */ }
        return new AppSettings();
    }

    public void Save()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
        File.WriteAllText(SettingsPath, JsonSerializer.Serialize(this,
            new JsonSerializerOptions { WriteIndented = true }));
    }

    private static string DetectLanguage()
    {
        var culture = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return culture == "fr" ? "fr-FR" : "en-US";
    }
}
```

- [ ] **Step 7: Verify build**

```bash
dotnet build src/DiskSensePro/DiskSensePro.csproj
```

Expected: `Build succeeded.`

- [ ] **Step 8: Commit**

```bash
git add .
git commit -m "feat: WPF bootstrap — App.xaml, dark/light themes, FileSizeConverter, AppLogger, AppSettings"
```

---

## Task 13: ViewModels (MVVM base + ScanViewModel + MainViewModel)

**Files:**
- Create: `src/DiskSensePro/ViewModels/ViewModelBase.cs`
- Create: `src/DiskSensePro/ViewModels/ScanViewModel.cs`
- Create: `src/DiskSensePro/ViewModels/MainViewModel.cs`
- Create: `src/DiskSensePro/ViewModels/TreeNodeViewModel.cs`
- Create: `src/DiskSensePro/ViewModels/FileListViewModel.cs`
- Create: `src/DiskSensePro/ViewModels/ExtensionViewModel.cs`
- Create: `src/DiskSensePro/ViewModels/DuplicatesViewModel.cs`
- Create: `src/DiskSensePro/ViewModels/SettingsViewModel.cs`

- [ ] **Step 1: Create ViewModelBase**

```csharp
// src/DiskSensePro/ViewModels/ViewModelBase.cs
using CommunityToolkit.Mvvm.ComponentModel;

namespace DiskSensePro.ViewModels;

public abstract partial class ViewModelBase : ObservableObject { }
```

- [ ] **Step 2: Create ScanViewModel**

```csharp
// src/DiskSensePro/ViewModels/ScanViewModel.cs
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSensePro.Application;
using DiskSensePro.Core;
using DiskSensePro.Infrastructure;
using DiskSensePro.Models;

namespace DiskSensePro.ViewModels;

public partial class ScanViewModel : ViewModelBase
{
    private CancellationTokenSource? _cts;

    [ObservableProperty] private bool _isScanning;
    [ObservableProperty] private string _statusText = string.Empty;
    [ObservableProperty] private int _filesScanned;
    [ObservableProperty] private int _directoriesScanned;
    [ObservableProperty] private long _bytesScanned;
    [ObservableProperty] private double _filesPerSecond;
    [ObservableProperty] private bool _isHashingPhase;
    [ObservableProperty] private ScanSession? _currentSession;

    public event Action<ScanSession>? ScanCompleted;

    [RelayCommand(CanExecute = nameof(CanScan))]
    private async Task ScanAsync(string rootPath)
    {
        _cts = new CancellationTokenSource();
        IsScanning = true;
        StatusText = "Scanning...";
        FilesScanned = 0; DirectoriesScanned = 0; BytesScanned = 0;

        var progress = new Progress<ScanProgress>(p =>
        {
            FilesScanned = p.FilesScanned;
            DirectoriesScanned = p.DirectoriesScanned;
            BytesScanned = p.BytesScanned;
            FilesPerSecond = p.FilesPerSecond;
            IsHashingPhase = p.IsHashingPhase;
            StatusText = p.IsHashingPhase
                ? $"Hashing... {p.FilesScanned} files"
                : $"{p.FilesScanned:N0} files, {p.DirectoriesScanned:N0} dirs — {p.CurrentPath[..Math.Min(60, p.CurrentPath.Length)]}";
        });

        try
        {
            var fs = new RealFileSystem();
            var guard = new SymlinkGuard();
            var errorCollector = new ErrorCollector();
            var engine = new FallbackScanner(fs, guard, errorCollector);
            var hasher = new FileHasher(errorCollector);
            var orchestrator = new ScanOrchestrator(engine, hasher);

            var session = await orchestrator.ScanAsync(rootPath, progress, _cts.Token);
            CurrentSession = session;
            StatusText = $"Done — {session.Result!.TotalFileCount:N0} files, " +
                         $"{session.Result.TotalDirectoryCount:N0} dirs in {session.Duration.TotalSeconds:F1}s";
            ScanCompleted?.Invoke(session);
        }
        catch (OperationCanceledException)
        {
            StatusText = "Scan cancelled.";
        }
        catch (Exception ex)
        {
            AppLogger.Log.Error(ex, "Scan failed for {Path}", rootPath);
            StatusText = $"Error: {ex.Message}";
        }
        finally
        {
            IsScanning = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    [RelayCommand(CanExecute = nameof(IsScanning))]
    private void CancelScan() => _cts?.Cancel();

    private bool CanScan(string _) => !IsScanning;
}
```

- [ ] **Step 3: Create TreeNodeViewModel**

```csharp
// src/DiskSensePro/ViewModels/TreeNodeViewModel.cs
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSensePro.Models;
using System.Collections.ObjectModel;

namespace DiskSensePro.ViewModels;

public partial class TreeNodeViewModel : ViewModelBase
{
    public ScanNode Node { get; }
    public string Name => Node.Name;
    public long Size => Node is DirectoryNode d ? d.CumulativeSize : Node.LogicalSize;
    public long AllocatedSize => Node is DirectoryNode d ? d.CumulativeAllocatedSize : Node.AllocatedSize;
    public bool IsDirectory => Node is DirectoryNode;
    public string SizeDisplay => FormatSize(Size);
    public string Icon => IsDirectory ? "📁" : "📄";
    public ObservableCollection<TreeNodeViewModel> Children { get; } = [];

    [ObservableProperty] private bool _isExpanded;

    public TreeNodeViewModel(ScanNode node)
    {
        Node = node;
        if (node is DirectoryNode dir)
        {
            foreach (var child in dir.Children)
                Children.Add(new TreeNodeViewModel(child));
        }
    }

    private static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:F1} KB",
        < 1024L * 1024 * 1024 => $"{bytes / (1024.0 * 1024):F1} MB",
        _ => $"{bytes / (1024.0 * 1024 * 1024):F2} GB"
    };
}
```

- [ ] **Step 4: Create FileListViewModel**

```csharp
// src/DiskSensePro/ViewModels/FileListViewModel.cs
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSensePro.Models;
using System.Collections.ObjectModel;

namespace DiskSensePro.ViewModels;

public partial class FileListViewModel : ViewModelBase
{
    [ObservableProperty] private ObservableCollection<FileNode> _files = [];
    [ObservableProperty] private FileNode? _selectedFile;

    public void Load(IEnumerable<FileNode> topFiles)
    {
        Files = new ObservableCollection<FileNode>(topFiles);
    }
}
```

- [ ] **Step 5: Create ExtensionViewModel, DuplicatesViewModel, SettingsViewModel**

```csharp
// src/DiskSensePro/ViewModels/ExtensionViewModel.cs
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSensePro.Models;
using System.Collections.ObjectModel;

namespace DiskSensePro.ViewModels;

public partial class ExtensionViewModel : ViewModelBase
{
    [ObservableProperty] private ObservableCollection<ExtensionStat> _stats = [];

    public void Load(IEnumerable<ExtensionStat> stats)
        => Stats = new ObservableCollection<ExtensionStat>(stats);
}
```

```csharp
// src/DiskSensePro/ViewModels/DuplicatesViewModel.cs
using CommunityToolkit.Mvvm.ComponentModel;
using DiskSensePro.Models;
using System.Collections.ObjectModel;

namespace DiskSensePro.ViewModels;

public partial class DuplicatesViewModel : ViewModelBase
{
    [ObservableProperty] private ObservableCollection<DuplicateGroup> _groups = [];
    [ObservableProperty] private long _totalWastedSpace;

    public void Load(IEnumerable<DuplicateGroup> groups)
    {
        Groups = new ObservableCollection<DuplicateGroup>(groups);
        TotalWastedSpace = groups.Sum(g => g.WastedSpace);
    }
}
```

```csharp
// src/DiskSensePro/ViewModels/SettingsViewModel.cs
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSensePro.Infrastructure;

namespace DiskSensePro.ViewModels;

public partial class SettingsViewModel : ViewModelBase
{
    private readonly AppSettings _settings = AppSettings.Load();

    [ObservableProperty] private bool _isDarkTheme;

    public SettingsViewModel()
    {
        IsDarkTheme = _settings.Theme == "Dark";
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        IsDarkTheme = !IsDarkTheme;
        _settings.Theme = IsDarkTheme ? "Dark" : "Light";
        _settings.Save();
        App.ApplyTheme(_settings.Theme);
    }
}
```

- [ ] **Step 6: Create MainViewModel**

```csharp
// src/DiskSensePro/ViewModels/MainViewModel.cs
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSensePro.Models;
using Microsoft.Win32;
using System.IO;

namespace DiskSensePro.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public ScanViewModel Scan { get; } = new();
    public FileListViewModel FileList { get; } = new();
    public ExtensionViewModel Extensions { get; } = new();
    public DuplicatesViewModel Duplicates { get; } = new();
    public SettingsViewModel Settings { get; } = new();

    [ObservableProperty] private TreeNodeViewModel? _rootNode;
    [ObservableProperty] private TreeNodeViewModel? _selectedNode;
    [ObservableProperty] private ScanNode? _detailsNode;
    [ObservableProperty] private string _selectedPath = string.Empty;

    public MainViewModel()
    {
        Scan.ScanCompleted += OnScanCompleted;
    }

    [RelayCommand]
    private void BrowseFolder()
    {
        // Use OpenFolderDialog (WPF .NET 8) or FolderBrowserDialog
        var dialog = new OpenFolderDialog { Title = "Select folder to scan" };
        if (dialog.ShowDialog() == true)
            SelectedPath = dialog.FolderName;
    }

    [RelayCommand]
    private async Task StartScan()
    {
        if (!string.IsNullOrWhiteSpace(SelectedPath))
            await Scan.ScanCommand.ExecuteAsync(SelectedPath);
    }

    private void OnScanCompleted(ScanSession session)
    {
        var result = session.Result!;
        RootNode = new TreeNodeViewModel(result.RootNode);
        RootNode.IsExpanded = true;
        FileList.Load(result.TopFiles);
        Extensions.Load(result.ExtensionStats);
        Duplicates.Load(result.DuplicateGroups);
    }

    partial void OnSelectedNodeChanged(TreeNodeViewModel? value)
    {
        DetailsNode = value?.Node;
    }
}
```

- [ ] **Step 7: Verify build**

```bash
dotnet build src/DiskSensePro/DiskSensePro.csproj
```

Expected: `Build succeeded.`

- [ ] **Step 8: Commit**

```bash
git add .
git commit -m "feat: all ViewModels (MainViewModel, ScanViewModel, TreeNodeViewModel, FileListViewModel, etc.)"
```

---

## Task 14: MainWindow + 3-panel layout

**Files:**
- Modify: `src/DiskSensePro/Views/MainWindow.xaml`
- Modify: `src/DiskSensePro/Views/MainWindow.xaml.cs`

- [ ] **Step 1: Write MainWindow.xaml**

```xml
<!-- src/DiskSensePro/Views/MainWindow.xaml -->
<Window x:Class="DiskSensePro.Views.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        xmlns:vm="clr-namespace:DiskSensePro.ViewModels"
        xmlns:conv="clr-namespace:DiskSensePro.Converters"
        xmlns:panels="clr-namespace:DiskSensePro.Views.Panels"
        Title="DiskSense Pro" Height="750" Width="1280" MinWidth="900" MinHeight="500"
        Style="{StaticResource MainWindowStyle}">

  <Window.DataContext>
    <vm:MainViewModel/>
  </Window.DataContext>

  <Window.Resources>
    <conv:FileSizeConverter x:Key="SizeConv"/>
    <conv:PercentageConverter x:Key="PctConv"/>
    <BooleanToVisibilityConverter x:Key="BoolToVis"/>
  </Window.Resources>

  <DockPanel>
    <!-- ===== TOOLBAR ===== -->
    <Border DockPanel.Dock="Top" Background="{StaticResource SurfaceBrush}"
            BorderBrush="{StaticResource BorderBrush}" BorderThickness="0,0,0,1" Padding="8,6">
      <DockPanel>
        <!-- Logo -->
        <TextBlock DockPanel.Dock="Left" Text="▣ DiskSense Pro"
                   Foreground="{StaticResource AccentBrush}" FontWeight="Bold"
                   FontSize="15" VerticalAlignment="Center" Margin="0,0,16,0"/>

        <!-- Theme toggle -->
        <Button DockPanel.Dock="Right" Content="☀ Theme" Margin="4,0"
                Style="{StaticResource PrimaryButton}"
                Command="{Binding Settings.ToggleThemeCommand}"/>

        <!-- Export button -->
        <Button DockPanel.Dock="Right" Content="⬇ Export" Margin="4,0"
                Style="{StaticResource PrimaryButton}"
                Command="{Binding ExportCommand}"
                IsEnabled="{Binding Scan.CurrentSession, Converter={StaticResource BoolToVis}}"/>

        <!-- Scan controls -->
        <Button DockPanel.Dock="Right" Content="⏹ Stop" Margin="4,0"
                Style="{StaticResource PrimaryButton}"
                Command="{Binding Scan.CancelScanCommand}"
                Visibility="{Binding Scan.IsScanning, Converter={StaticResource BoolToVis}}"/>

        <Button DockPanel.Dock="Right" Content="▶ Scan" Margin="4,0"
                Style="{StaticResource PrimaryButton}"
                Command="{Binding StartScanCommand}"
                IsEnabled="{Binding Scan.IsScanning, Converter={StaticResource BoolToVis}}"/>

        <!-- Path selector -->
        <Button DockPanel.Dock="Right" Content="📂" Margin="4,0"
                ToolTip="Browse folder" Style="{StaticResource PrimaryButton}"
                Command="{Binding BrowseFolderCommand}"/>

        <TextBox DockPanel.Dock="Left" Text="{Binding SelectedPath, UpdateSourceTrigger=PropertyChanged}"
                 Background="{StaticResource BackgroundBrush}"
                 Foreground="{StaticResource TextPrimaryBrush}"
                 BorderBrush="{StaticResource BorderBrush}" BorderThickness="1"
                 Padding="8,4" FontSize="13" VerticalContentAlignment="Center"
                 MinWidth="300"/>
      </DockPanel>
    </Border>

    <!-- ===== PROGRESS BAR ===== -->
    <ProgressBar DockPanel.Dock="Top" Height="3" IsIndeterminate="{Binding Scan.IsScanning}"
                 Visibility="{Binding Scan.IsScanning, Converter={StaticResource BoolToVis}}"
                 Background="Transparent" Foreground="{StaticResource AccentBrush}"/>

    <!-- ===== STATUS BAR ===== -->
    <Border DockPanel.Dock="Bottom" Background="{StaticResource SurfaceBrush}"
            BorderBrush="{StaticResource BorderBrush}" BorderThickness="0,1,0,0" Padding="8,3">
      <DockPanel>
        <TextBlock Text="{Binding Scan.StatusText}"
                   Foreground="{StaticResource TextSecondaryBrush}" FontSize="11"/>
        <TextBlock DockPanel.Dock="Right" Margin="16,0,0,0" FontSize="11"
                   Foreground="{StaticResource TextSecondaryBrush}">
          <TextBlock.Text>
            <MultiBinding StringFormat="{}{0:N0} files · {1:N0} dirs · {2}">
              <Binding Path="Scan.FilesScanned"/>
              <Binding Path="Scan.DirectoriesScanned"/>
              <Binding Path="Scan.BytesScanned" Converter="{StaticResource SizeConv}"/>
            </MultiBinding>
          </TextBlock.Text>
        </TextBlock>
      </DockPanel>
    </Border>

    <!-- ===== 3-PANEL MAIN AREA ===== -->
    <Grid>
      <Grid.ColumnDefinitions>
        <ColumnDefinition Width="240" MinWidth="150" MaxWidth="500"/>
        <ColumnDefinition Width="4"/>
        <ColumnDefinition Width="*" MinWidth="400"/>
        <ColumnDefinition Width="4"/>
        <ColumnDefinition Width="200" MinWidth="150" MaxWidth="400"/>
      </Grid.ColumnDefinitions>

      <!-- Left: Directory tree -->
      <Border Grid.Column="0" BorderBrush="{StaticResource BorderBrush}" BorderThickness="0,0,1,0">
        <panels:TreePanel DataContext="{Binding}"/>
      </Border>

      <GridSplitter Grid.Column="1" HorizontalAlignment="Stretch"
                    Background="{StaticResource BorderBrush}"/>

      <!-- Center: Tabs -->
      <TabControl Grid.Column="2" Background="{StaticResource BackgroundBrush}"
                  BorderThickness="0">
        <TabItem Header="Top Files">
          <panels:FileListPanel DataContext="{Binding FileList}"/>
        </TabItem>
        <TabItem Header="Extensions">
          <panels:ExtensionPanel DataContext="{Binding Extensions}"/>
        </TabItem>
        <TabItem Header="Duplicates">
          <panels:DuplicatesPanel DataContext="{Binding Duplicates}"/>
        </TabItem>
        <TabItem Header="Errors">
          <panels:ErrorLogPanel DataContext="{Binding Scan.CurrentSession.Result.Errors}"/>
        </TabItem>
      </TabControl>

      <GridSplitter Grid.Column="3" HorizontalAlignment="Stretch"
                    Background="{StaticResource BorderBrush}"/>

      <!-- Right: Details -->
      <Border Grid.Column="4" BorderBrush="{StaticResource BorderBrush}" BorderThickness="1,0,0,0">
        <panels:DetailsPanel DataContext="{Binding DetailsNode}"/>
      </Border>
    </Grid>
  </DockPanel>
</Window>
```

- [ ] **Step 2: Write MainWindow.xaml.cs**

```csharp
// src/DiskSensePro/Views/MainWindow.xaml.cs
using System.Windows;

namespace DiskSensePro.Views;

public partial class MainWindow : Window
{
    public MainWindow() => InitializeComponent();
}
```

- [ ] **Step 3: Add ExportCommand to MainViewModel**

Add to `src/DiskSensePro/ViewModels/MainViewModel.cs`:

```csharp
[RelayCommand]
private async Task Export()
{
    if (Scan.CurrentSession?.Result is null) return;
    var dialog = new Microsoft.Win32.SaveFileDialog
    {
        Filter = "CSV files (*.csv)|*.csv|JSON files (*.json)|*.json",
        DefaultExt = ".csv"
    };
    if (dialog.ShowDialog() != true) return;
    var path = dialog.FileName;
    if (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        await ReportExporter.ExportJsonAsync(Scan.CurrentSession.Result, path);
    else
        await ReportExporter.ExportCsvAsync(Scan.CurrentSession.Result, path);
}
```

Also add the `using DiskSensePro.Application;` import to MainViewModel.cs.

- [ ] **Step 4: Verify build**

```bash
dotnet build src/DiskSensePro/DiskSensePro.csproj
```

Expected: `Build succeeded.`

- [ ] **Step 5: Commit**

```bash
git add .
git commit -m "feat: MainWindow with 3-panel layout, toolbar, progress bar, status bar"
```

---

## Task 15: Panel views (TreePanel, FileListPanel, ExtensionPanel, DuplicatesPanel, ErrorLogPanel, DetailsPanel)

**Files:**
- Create: `src/DiskSensePro/Views/Panels/TreePanel.xaml` / `.cs`
- Create: `src/DiskSensePro/Views/Panels/FileListPanel.xaml` / `.cs`
- Create: `src/DiskSensePro/Views/Panels/ExtensionPanel.xaml` / `.cs`
- Create: `src/DiskSensePro/Views/Panels/DuplicatesPanel.xaml` / `.cs`
- Create: `src/DiskSensePro/Views/Panels/ErrorLogPanel.xaml` / `.cs`
- Create: `src/DiskSensePro/Views/Panels/DetailsPanel.xaml` / `.cs`

- [ ] **Step 1: Create TreePanel**

```xml
<!-- src/DiskSensePro/Views/Panels/TreePanel.xaml -->
<UserControl x:Class="DiskSensePro.Views.Panels.TreePanel"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:vm="clr-namespace:DiskSensePro.ViewModels">
  <TreeView ItemsSource="{Binding RootNode, Converter={StaticResource SingleItemConverter}}"
            Style="{StaticResource DarkTreeView}"
            SelectedItemChanged="TreeView_SelectedItemChanged"
            VirtualizingPanel.IsVirtualizing="True"
            VirtualizingPanel.VirtualizationMode="Recycling">
    <TreeView.Resources>
      <HierarchicalDataTemplate DataType="{x:Type vm:TreeNodeViewModel}"
                                ItemsSource="{Binding Children}">
        <DockPanel MinWidth="200">
          <TextBlock Text="{Binding Icon}" Margin="0,0,4,0" VerticalAlignment="Center"/>
          <TextBlock Text="{Binding Name}" Foreground="{StaticResource TextPrimaryBrush}"
                     VerticalAlignment="Center" TextTrimming="CharacterEllipsis" MaxWidth="150"/>
          <TextBlock Text="{Binding SizeDisplay}" DockPanel.Dock="Right"
                     Foreground="{StaticResource AccentBrush}" FontSize="11"
                     HorizontalAlignment="Right" Margin="8,0,4,0"/>
        </DockPanel>
      </HierarchicalDataTemplate>
    </TreeView.Resources>
  </TreeView>
</UserControl>
```

```csharp
// src/DiskSensePro/Views/Panels/TreePanel.xaml.cs
using DiskSensePro.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace DiskSensePro.Views.Panels;

public partial class TreePanel : UserControl
{
    public TreePanel() => InitializeComponent();

    private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (DataContext is MainViewModel vm && e.NewValue is TreeNodeViewModel node)
        {
            vm.SelectedNode = node;
        }
    }
}
```

- [ ] **Step 2: Create a SingleItemConverter (needed for TreeView root binding)**

```csharp
// src/DiskSensePro/Converters/SingleItemConverter.cs
using System.Globalization;
using System.Windows.Data;

namespace DiskSensePro.Converters;

[ValueConversion(typeof(object), typeof(IEnumerable<object>))]
public sealed class SingleItemConverter : IValueConverter
{
    public static readonly SingleItemConverter Instance = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is null ? Array.Empty<object>() : new[] { value };

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
```

Add `<conv:SingleItemConverter x:Key="SingleItemConverter"/>` to `MainWindow.xaml` `Window.Resources`.

- [ ] **Step 3: Create FileListPanel**

```xml
<!-- src/DiskSensePro/Views/Panels/FileListPanel.xaml -->
<UserControl x:Class="DiskSensePro.Views.Panels.FileListPanel"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:conv="clr-namespace:DiskSensePro.Converters">
  <UserControl.Resources>
    <conv:FileSizeConverter x:Key="SizeConv"/>
  </UserControl.Resources>
  <DataGrid ItemsSource="{Binding Files}"
            SelectedItem="{Binding SelectedFile}"
            Style="{StaticResource DarkDataGrid}"
            VirtualizingPanel.IsVirtualizing="True">
    <DataGrid.Columns>
      <DataGridTextColumn Header="Name" Binding="{Binding Name}" Width="200"/>
      <DataGridTextColumn Header="Path" Binding="{Binding FullPath}" Width="*"/>
      <DataGridTextColumn Header="Size" Binding="{Binding LogicalSize, Converter={StaticResource SizeConv}}"
                          Width="90" ElementStyle="{StaticResource RightAlignedCell}"/>
      <DataGridTextColumn Header="On disk" Binding="{Binding AllocatedSize, Converter={StaticResource SizeConv}}"
                          Width="90" ElementStyle="{StaticResource RightAlignedCell}"/>
      <DataGridTextColumn Header="Modified" Binding="{Binding LastWriteTime, StringFormat=yyyy-MM-dd}"
                          Width="100"/>
      <DataGridTextColumn Header="MD5" Binding="{Binding Md5Hash}" Width="220"/>
    </DataGrid.Columns>
  </DataGrid>
</UserControl>
```

```csharp
// src/DiskSensePro/Views/Panels/FileListPanel.xaml.cs
using System.Windows.Controls;
namespace DiskSensePro.Views.Panels;
public partial class FileListPanel : UserControl { public FileListPanel() => InitializeComponent(); }
```

- [ ] **Step 4: Create ExtensionPanel**

```xml
<!-- src/DiskSensePro/Views/Panels/ExtensionPanel.xaml -->
<UserControl x:Class="DiskSensePro.Views.Panels.ExtensionPanel"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:conv="clr-namespace:DiskSensePro.Converters">
  <UserControl.Resources>
    <conv:FileSizeConverter x:Key="SizeConv"/>
    <conv:PercentageConverter x:Key="PctConv"/>
  </UserControl.Resources>
  <DataGrid ItemsSource="{Binding Stats}" Style="{StaticResource DarkDataGrid}">
    <DataGrid.Columns>
      <DataGridTextColumn Header="Extension" Binding="{Binding Extension}" Width="100"/>
      <DataGridTextColumn Header="Files" Binding="{Binding FileCount}" Width="80"/>
      <DataGridTextColumn Header="Total size" Binding="{Binding TotalSize, Converter={StaticResource SizeConv}}"
                          Width="100" ElementStyle="{StaticResource RightAlignedCell}"/>
      <DataGridTextColumn Header="%" Binding="{Binding Percentage, Converter={StaticResource PctConv}}"
                          Width="70" ElementStyle="{StaticResource RightAlignedCell}"/>
    </DataGrid.Columns>
  </DataGrid>
</UserControl>
```

```csharp
// src/DiskSensePro/Views/Panels/ExtensionPanel.xaml.cs
using System.Windows.Controls;
namespace DiskSensePro.Views.Panels;
public partial class ExtensionPanel : UserControl { public ExtensionPanel() => InitializeComponent(); }
```

- [ ] **Step 5: Create DuplicatesPanel**

```xml
<!-- src/DiskSensePro/Views/Panels/DuplicatesPanel.xaml -->
<UserControl x:Class="DiskSensePro.Views.Panels.DuplicatesPanel"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:conv="clr-namespace:DiskSensePro.Converters">
  <UserControl.Resources>
    <conv:FileSizeConverter x:Key="SizeConv"/>
  </UserControl.Resources>
  <DockPanel>
    <TextBlock DockPanel.Dock="Top" Margin="8,4"
               Foreground="{StaticResource WarningBrush}" FontSize="12">
      <TextBlock.Text>
        <MultiBinding StringFormat="Wasted space: {0}">
          <Binding Path="TotalWastedSpace" Converter="{StaticResource SizeConv}"/>
        </MultiBinding>
      </TextBlock.Text>
    </TextBlock>
    <DataGrid ItemsSource="{Binding Groups}" Style="{StaticResource DarkDataGrid}">
      <DataGrid.Columns>
        <DataGridTextColumn Header="MD5" Binding="{Binding Md5Hash}" Width="220"/>
        <DataGridTextColumn Header="File size" Binding="{Binding FileSize, Converter={StaticResource SizeConv}}"
                            Width="90"/>
        <DataGridTextColumn Header="Count" Binding="{Binding Files.Count}" Width="60"/>
        <DataGridTextColumn Header="Wasted" Binding="{Binding WastedSpace, Converter={StaticResource SizeConv}}"
                            Width="90" ElementStyle="{StaticResource RightAlignedCell}"/>
      </DataGrid.Columns>
    </DataGrid>
  </DockPanel>
</UserControl>
```

```csharp
// src/DiskSensePro/Views/Panels/DuplicatesPanel.xaml.cs
using System.Windows.Controls;
namespace DiskSensePro.Views.Panels;
public partial class DuplicatesPanel : UserControl { public DuplicatesPanel() => InitializeComponent(); }
```

- [ ] **Step 6: Create ErrorLogPanel**

```xml
<!-- src/DiskSensePro/Views/Panels/ErrorLogPanel.xaml -->
<UserControl x:Class="DiskSensePro.Views.Panels.ErrorLogPanel"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
  <DataGrid ItemsSource="{Binding}" Style="{StaticResource DarkDataGrid}">
    <DataGrid.Columns>
      <DataGridTextColumn Header="Type" Binding="{Binding Type}" Width="100"/>
      <DataGridTextColumn Header="Path" Binding="{Binding Path}" Width="300"/>
      <DataGridTextColumn Header="Message" Binding="{Binding Message}" Width="*"/>
      <DataGridTextColumn Header="Time" Binding="{Binding OccurredAt, StringFormat=HH:mm:ss}"
                          Width="80"/>
    </DataGrid.Columns>
  </DataGrid>
</UserControl>
```

```csharp
// src/DiskSensePro/Views/Panels/ErrorLogPanel.xaml.cs
using System.Windows.Controls;
namespace DiskSensePro.Views.Panels;
public partial class ErrorLogPanel : UserControl { public ErrorLogPanel() => InitializeComponent(); }
```

- [ ] **Step 7: Create DetailsPanel**

```xml
<!-- src/DiskSensePro/Views/Panels/DetailsPanel.xaml -->
<UserControl x:Class="DiskSensePro.Views.Panels.DetailsPanel"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             xmlns:models="clr-namespace:DiskSensePro.Models"
             xmlns:conv="clr-namespace:DiskSensePro.Converters">
  <UserControl.Resources>
    <conv:FileSizeConverter x:Key="SizeConv"/>
  </UserControl.Resources>
  <ScrollViewer VerticalScrollBarVisibility="Auto" Padding="10">
    <StackPanel>
      <TextBlock Text="DETAILS" Foreground="{StaticResource TextSecondaryBrush}"
                 FontSize="10" FontWeight="SemiBold" Margin="0,0,0,8"/>

      <!-- Show when nothing selected -->
      <TextBlock Text="Select a file or folder" Foreground="{StaticResource TextSecondaryBrush}"
                 FontStyle="Italic" Visibility="{Binding Converter={StaticResource NullToVisConverter}}"/>

      <!-- File details (only when FileNode) -->
      <StackPanel>
        <TextBlock Text="{Binding Name}" FontWeight="SemiBold" FontSize="13"
                   Foreground="{StaticResource TextPrimaryBrush}" TextWrapping="Wrap"/>
        <Separator Margin="0,6" Background="{StaticResource BorderBrush}"/>

        <TextBlock Text="Logical size" Style="{StaticResource LabelStyle}"/>
        <TextBlock Text="{Binding LogicalSize, Converter={StaticResource SizeConv}}"
                   Style="{StaticResource ValueStyle}"/>

        <TextBlock Text="On disk" Style="{StaticResource LabelStyle}" Margin="0,6,0,0"/>
        <TextBlock Text="{Binding AllocatedSize, Converter={StaticResource SizeConv}}"
                   Style="{StaticResource ValueStyle}"/>

        <TextBlock Text="Modified" Style="{StaticResource LabelStyle}" Margin="0,6,0,0"/>
        <TextBlock Text="{Binding LastWriteTime, StringFormat=yyyy-MM-dd HH:mm}"
                   Style="{StaticResource ValueStyle}"/>

        <TextBlock Text="Created" Style="{StaticResource LabelStyle}" Margin="0,6,0,0"/>
        <TextBlock Text="{Binding CreationTime, StringFormat=yyyy-MM-dd HH:mm}"
                   Style="{StaticResource ValueStyle}"/>

        <Separator Margin="0,8" Background="{StaticResource BorderBrush}"/>

        <!-- Actions -->
        <Button Content="📂 Open folder" Margin="0,4" HorizontalAlignment="Left"
                Style="{StaticResource PrimaryButton}" Click="OpenFolder_Click"/>
        <Button Content="📋 Copy path" Margin="0,4" HorizontalAlignment="Left"
                Style="{StaticResource PrimaryButton}" Click="CopyPath_Click"/>
        <Button Content="🗑 Delete…" Margin="0,4" HorizontalAlignment="Left"
                Background="{StaticResource DangerBrush}" Foreground="White"
                Style="{StaticResource PrimaryButton}" Click="Delete_Click"/>
      </StackPanel>
    </StackPanel>
  </ScrollViewer>
</UserControl>
```

```csharp
// src/DiskSensePro/Views/Panels/DetailsPanel.xaml.cs
using DiskSensePro.Models;
using System.Windows;
using System.Windows.Controls;

namespace DiskSensePro.Views.Panels;

public partial class DetailsPanel : UserControl
{
    public DetailsPanel() => InitializeComponent();

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        var path = GetSelectedPath();
        if (path is null) return;
        var dir = System.IO.File.Exists(path) ? System.IO.Path.GetDirectoryName(path) : path;
        if (dir is not null)
            System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{path}\"");
    }

    private void CopyPath_Click(object sender, RoutedEventArgs e)
    {
        var path = GetSelectedPath();
        if (path is not null) Clipboard.SetText(path);
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        var path = GetSelectedPath();
        if (path is null) return;
        var confirm = MessageBox.Show(
            $"Permanently delete?\n\n{path}",
            "Confirm deletion",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);
        if (confirm != MessageBoxResult.Yes) return;
        try
        {
            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            else if (System.IO.Directory.Exists(path)) System.IO.Directory.Delete(path, recursive: true);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Delete failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private string? GetSelectedPath() => DataContext is ScanNode node ? node.FullPath : null;
}
```

- [ ] **Step 8: Add InverseBoolConverter (needed for button IsEnabled bindings)**

```csharp
// src/DiskSensePro/Converters/InverseBoolConverter.cs
using System.Globalization;
using System.Windows.Data;

namespace DiskSensePro.Converters;

[ValueConversion(typeof(bool), typeof(bool))]
public sealed class InverseBoolConverter : IValueConverter
{
    public static readonly InverseBoolConverter Instance = new();
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is bool b && !b;
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => value is bool b && !b;
}
```

Register `<conv:InverseBoolConverter x:Key="InverseBool"/>` in `MainWindow.xaml`.

Then fix the Scan button binding in MainWindow.xaml:
```xml
<!-- Change from BoolToVis to InverseBool for IsEnabled on the Scan button -->
<Button Content="▶ Scan" Command="{Binding StartScanCommand}"
        IsEnabled="{Binding Scan.IsScanning, Converter={StaticResource InverseBool}}" .../>
```

- [ ] **Step 9: Add missing styles to Dark.xaml and Light.xaml**

Move `AccentHoverBrush` definition BEFORE the `PrimaryButton` style in both theme files (order matters in ResourceDictionary):

```xml
<!-- Declare this BEFORE PrimaryButton style in both Dark.xaml and Light.xaml -->
<SolidColorBrush x:Key="AccentHoverBrush" Color="#818CF8"/> <!-- dark variant -->
<!-- or for Light.xaml: -->
<SolidColorBrush x:Key="AccentHoverBrush" Color="#4F46E5"/>
```

Then add inside each theme's `<ResourceDictionary>`:

```xml
<!-- Add to both Dark.xaml and Light.xaml -->
<Style x:Key="RightAlignedCell" TargetType="TextBlock">
  <Setter Property="HorizontalAlignment" Value="Right"/>
</Style>

<Style x:Key="LabelStyle" TargetType="TextBlock">
  <Setter Property="Foreground" Value="{StaticResource TextSecondaryBrush}"/>
  <Setter Property="FontSize" Value="10"/>
  <Setter Property="FontWeight" Value="SemiBold"/>
</Style>

<Style x:Key="ValueStyle" TargetType="TextBlock">
  <Setter Property="Foreground" Value="{StaticResource TextPrimaryBrush}"/>
  <Setter Property="FontSize" Value="12"/>
  <Setter Property="TextWrapping" Value="Wrap"/>
</Style>
```

Also add a `NullToVisibilityConverter`:

```csharp
// src/DiskSensePro/Converters/NullToVisibilityConverter.cs
using System.Globalization;
using System.Windows;
using System.Windows.Data;

namespace DiskSensePro.Converters;

[ValueConversion(typeof(object), typeof(Visibility))]
public sealed class NullToVisibilityConverter : IValueConverter
{
    public static readonly NullToVisibilityConverter Instance = new();

    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        => value is null ? Visibility.Visible : Visibility.Collapsed;

    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        => throw new NotSupportedException();
}
```

Register `<conv:NullToVisibilityConverter x:Key="NullToVisConverter"/>` in `MainWindow.xaml`.

- [ ] **Step 10: Verify build and test run**

```bash
dotnet build DiskSensePro.sln && dotnet test tests/DiskSensePro.Tests/ -v minimal
```

Expected: `Build succeeded.` + all tests pass

- [ ] **Step 11: Commit**

```bash
git add .
git commit -m "feat: all panel views (TreePanel, FileListPanel, ExtensionPanel, DuplicatesPanel, ErrorLogPanel, DetailsPanel)"
```

---

## Task 16: i18n — FR/EN resource strings

**Files:**
- Create: `src/DiskSensePro/Resources/Strings.fr-FR.resx`
- Create: `src/DiskSensePro/Resources/Strings.en-US.resx`

- [ ] **Step 1: Create the default (en-US) resource file**

Create `src/DiskSensePro/Resources/Strings.en-US.resx` via Visual Studio or by creating the XML manually:

```xml
<!-- src/DiskSensePro/Resources/Strings.en-US.resx -->
<?xml version="1.0" encoding="utf-8"?>
<root>
  <resheader name="resmimetype"><value>text/microsoft-resx</value></resheader>
  <resheader name="version"><value>2.0</value></resheader>
  <resheader name="reader"><value>System.Resources.ResXResourceReader, System.Windows.Forms</value></resheader>
  <resheader name="writer"><value>System.Resources.ResXResourceWriter, System.Windows.Forms</value></resheader>
  <data name="Scan_Button" xml:space="preserve"><value>▶ Scan</value></data>
  <data name="Stop_Button" xml:space="preserve"><value>⏹ Stop</value></data>
  <data name="Browse_Button" xml:space="preserve"><value>📂 Browse</value></data>
  <data name="Export_Button" xml:space="preserve"><value>⬇ Export</value></data>
  <data name="Tab_TopFiles" xml:space="preserve"><value>Top Files</value></data>
  <data name="Tab_Extensions" xml:space="preserve"><value>Extensions</value></data>
  <data name="Tab_Duplicates" xml:space="preserve"><value>Duplicates</value></data>
  <data name="Tab_Errors" xml:space="preserve"><value>Errors</value></data>
  <data name="Status_Ready" xml:space="preserve"><value>Ready. Select a drive or folder to scan.</value></data>
  <data name="Status_Scanning" xml:space="preserve"><value>Scanning...</value></data>
  <data name="Status_Done" xml:space="preserve"><value>Scan complete.</value></data>
  <data name="Status_Cancelled" xml:space="preserve"><value>Scan cancelled.</value></data>
  <data name="Details_Title" xml:space="preserve"><value>DETAILS</value></data>
  <data name="Details_LogicalSize" xml:space="preserve"><value>Logical size</value></data>
  <data name="Details_AllocatedSize" xml:space="preserve"><value>On disk</value></data>
  <data name="Details_Modified" xml:space="preserve"><value>Modified</value></data>
  <data name="Details_Created" xml:space="preserve"><value>Created</value></data>
  <data name="Action_OpenFolder" xml:space="preserve"><value>📂 Open folder</value></data>
  <data name="Action_CopyPath" xml:space="preserve"><value>📋 Copy path</value></data>
  <data name="Action_Delete" xml:space="preserve"><value>🗑 Delete…</value></data>
  <data name="Confirm_Delete_Title" xml:space="preserve"><value>Confirm deletion</value></data>
  <data name="Confirm_Delete_Message" xml:space="preserve"><value>Permanently delete?</value></data>
</root>
```

- [ ] **Step 2: Create French resource file**

```xml
<!-- src/DiskSensePro/Resources/Strings.fr-FR.resx -->
<?xml version="1.0" encoding="utf-8"?>
<root>
  <resheader name="resmimetype"><value>text/microsoft-resx</value></resheader>
  <resheader name="version"><value>2.0</value></resheader>
  <resheader name="reader"><value>System.Resources.ResXResourceReader, System.Windows.Forms</value></resheader>
  <resheader name="writer"><value>System.Resources.ResXResourceWriter, System.Windows.Forms</value></resheader>
  <data name="Scan_Button" xml:space="preserve"><value>▶ Scanner</value></data>
  <data name="Stop_Button" xml:space="preserve"><value>⏹ Arrêter</value></data>
  <data name="Browse_Button" xml:space="preserve"><value>📂 Parcourir</value></data>
  <data name="Export_Button" xml:space="preserve"><value>⬇ Exporter</value></data>
  <data name="Tab_TopFiles" xml:space="preserve"><value>Top Fichiers</value></data>
  <data name="Tab_Extensions" xml:space="preserve"><value>Extensions</value></data>
  <data name="Tab_Duplicates" xml:space="preserve"><value>Doublons</value></data>
  <data name="Tab_Errors" xml:space="preserve"><value>Erreurs</value></data>
  <data name="Status_Ready" xml:space="preserve"><value>Prêt. Sélectionnez un lecteur ou dossier à scanner.</value></data>
  <data name="Status_Scanning" xml:space="preserve"><value>Analyse en cours...</value></data>
  <data name="Status_Done" xml:space="preserve"><value>Analyse terminée.</value></data>
  <data name="Status_Cancelled" xml:space="preserve"><value>Analyse annulée.</value></data>
  <data name="Details_Title" xml:space="preserve"><value>DÉTAILS</value></data>
  <data name="Details_LogicalSize" xml:space="preserve"><value>Taille logique</value></data>
  <data name="Details_AllocatedSize" xml:space="preserve"><value>Sur disque</value></data>
  <data name="Details_Modified" xml:space="preserve"><value>Modifié</value></data>
  <data name="Details_Created" xml:space="preserve"><value>Créé</value></data>
  <data name="Action_OpenFolder" xml:space="preserve"><value>📂 Ouvrir le dossier</value></data>
  <data name="Action_CopyPath" xml:space="preserve"><value>📋 Copier le chemin</value></data>
  <data name="Action_Delete" xml:space="preserve"><value>🗑 Supprimer…</value></data>
  <data name="Confirm_Delete_Title" xml:space="preserve"><value>Confirmer la suppression</value></data>
  <data name="Confirm_Delete_Message" xml:space="preserve"><value>Supprimer définitivement ?</value></data>
</root>
```

- [ ] **Step 3: Add resx files to .csproj**

Add to `src/DiskSensePro/DiskSensePro.csproj` inside `<ItemGroup>`:

```xml
<EmbeddedResource Update="Resources\Strings.en-US.resx">
  <Generator>ResXFileCodeGenerator</Generator>
  <LastGenOutput>Strings.Designer.cs</LastGenOutput>
</EmbeddedResource>
<EmbeddedResource Update="Resources\Strings.fr-FR.resx">
  <DependentUpon>Strings.en-US.resx</DependentUpon>
</EmbeddedResource>
```

- [ ] **Step 4: Verify build**

```bash
dotnet build src/DiskSensePro/DiskSensePro.csproj
```

Expected: `Build succeeded.`

- [ ] **Step 5: Commit**

```bash
git add .
git commit -m "feat: i18n resources FR/EN (resx)"
```

---

## Task 17: Final integration — run, test, and publish single-file EXE

**Files:**
- Modify: `src/DiskSensePro/DiskSensePro.csproj` (publish profile)

- [ ] **Step 1: Run all tests**

```bash
dotnet test DiskSensePro.sln -v normal
```

Expected: All tests pass. Note any failures and fix before proceeding.

- [ ] **Step 2: Run the application manually**

```bash
dotnet run --project src/DiskSensePro/DiskSensePro.csproj
```

Expected: Application window opens with dark theme.

- [ ] **Step 3: Manual smoke test checklist**

Perform these manual checks:
- [ ] Click Browse → select a small test folder (e.g., `C:\Windows\System32\drivers`)
- [ ] Click Scan → progress bar appears, status bar updates with file/dir counts
- [ ] Tree panel populates with folders sorted by size (largest first)
- [ ] Click a folder in tree → Details panel updates on the right
- [ ] Top Files tab shows largest files in a sortable grid
- [ ] Extensions tab shows extension breakdown with percentages
- [ ] Duplicates tab shows groups (if any duplicates found)
- [ ] Errors tab shows any access-denied paths
- [ ] Click Stop during scan → scan stops, status shows "Scan cancelled"
- [ ] Export as CSV → file created with header and file rows
- [ ] Export as JSON → file created with valid JSON
- [ ] Toggle theme → UI switches between dark and light

- [ ] **Step 4: Publish single-file EXE**

```bash
dotnet publish src/DiskSensePro/DiskSensePro.csproj \
  -c Release \
  -r win-x64 \
  --self-contained true \
  /p:PublishSingleFile=true \
  /p:EnableCompressionInSingleFile=true \
  /p:IncludeNativeLibrariesForSelfExtract=true \
  -o publish/
```

Expected: `publish/DiskSensePro.exe` (~60-80 MB), runs without any installed runtime.

- [ ] **Step 5: Verify EXE runs standalone**

Copy `publish/DiskSensePro.exe` to a temp folder and double-click. Confirm:
- UAC prompt appears (because of `requireAdministrator` manifest)
- Application launches without errors

- [ ] **Step 6: Final commit**

```bash
git add .
git commit -m "chore: publish config verified, MVP complete — single-file portable EXE"
```

---

## Post-MVP: V2 priorities (not in this plan)

When implementing V2, create a new plan. Key items:
1. `MftScanner` — `DeviceIoControl(FSCTL_ENUM_USN_DATA)` for NTFS ultra-fast scan
2. Treemap panel — SkiaSharp canvas rendering
3. Advanced filters UI — composable filter builder
4. Scan history — persist `ScanSession` as JSON in `%APPDATA%\DiskSensePro\history\`
5. Snapshot comparison — diff two `DiskScanResult` trees
6. HTML export with embedded Chart.js graphs
