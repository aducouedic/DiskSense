using DiskSensePro.Models;
using System.IO;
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
    /// Files with LogicalSize == 0 are always hashed (empty files can be duplicates).
    /// </summary>
    public async Task ComputeHashesAsync(
        IReadOnlyList<FileNode> files,
        IProgress<ScanProgress> progress,
        CancellationToken cancellationToken)
    {
        // Group by size to find candidates (only for non-zero sizes)
        var sizeGroups = files.GroupBy(f => f.LogicalSize)
                              .Where(g => g.Count() > 1)
                              .SelectMany(g => g)
                              .ToHashSet();

        // Mark skipped files
        foreach (var f in files)
        {
            if (f.LogicalSize > MaxHashSizeBytes)
                f.HashSkipped = true;
            else if (f.LogicalSize > 0 && !sizeGroups.Contains(f))
                f.HashSkipped = true;
            // LogicalSize == 0 files are never skipped (empty files can be duplicates)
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
                        progress.Report(new ScanProgress(count, 0, 0, null, 0, IsHashingPhase: true));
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
