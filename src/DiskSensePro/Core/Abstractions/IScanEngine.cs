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
