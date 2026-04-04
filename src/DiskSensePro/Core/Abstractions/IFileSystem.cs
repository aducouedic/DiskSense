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
