using DiskSensePro.Core.Abstractions;
using DiskSensePro.Core.Models;

namespace DiskSensePro.Tests.Helpers;

/// <summary>In-memory file system for unit tests. Call AddFile/AddDirectory to populate.</summary>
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
