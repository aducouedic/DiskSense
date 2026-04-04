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
