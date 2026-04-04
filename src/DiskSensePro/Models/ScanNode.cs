using System.IO;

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
