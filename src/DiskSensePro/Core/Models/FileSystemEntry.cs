using System.IO;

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
