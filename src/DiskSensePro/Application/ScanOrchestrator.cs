using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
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

        // Get errors from engine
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

        // Create root node
        var rootName = Path.GetFileName(rootPath.TrimEnd('\\', '/'));
        var root = new DirectoryNode
        {
            Name = string.IsNullOrEmpty(rootName) ? rootPath : rootName,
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
                    Name = e.Name,
                    FullPath = e.FullPath,
                    LastWriteTime = e.LastWriteTime,
                    CreationTime = e.CreationTime,
                    Attributes = e.Attributes,
                    IsSymlink = e.IsSymlink,
                    IsJunction = e.IsJunction
                };
            }
        }

        // Second pass: attach entries to their parents
        foreach (var e in entries)
        {
            var parentPath = e.ParentPath ?? Path.GetDirectoryName(e.FullPath);
            if (parentPath is null || !dirNodes.TryGetValue(parentPath, out var parent))
                continue;

            if (e.IsDirectory)
            {
                if (dirNodes.TryGetValue(e.FullPath, out var childDir) && !ReferenceEquals(childDir, parent))
                    parent.AddChild(childDir);
            }
            else
            {
                parent.AddChild(new FileNode
                {
                    Name = e.Name,
                    FullPath = e.FullPath,
                    LogicalSize = e.LogicalSize,
                    AllocatedSize = e.AllocatedSize,
                    LastWriteTime = e.LastWriteTime,
                    CreationTime = e.CreationTime,
                    LastAccessTime = e.LastAccessTime,
                    Attributes = e.Attributes,
                    IsSymlink = e.IsSymlink
                });
            }
        }

        root.SortChildrenBySize();
        return root;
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
        if (_engine is FallbackScanner fs)
            return fs.Errors.GetAll().ToList();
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
