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

    /// <summary>Exposes the error collector so callers can retrieve accumulated errors.</summary>
    public ErrorCollector Errors => _errors;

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
                        await Task.Yield();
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
