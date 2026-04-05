using DiskSensePro.Models;
using System.IO;

namespace DiskSensePro.Application;

public sealed class FilterEngine
{
    public long? MinSizeBytes { get; set; }
    public long? MaxSizeBytes { get; set; }
    public HashSet<string> Extensions { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    public DateTime? ModifiedAfter { get; set; }
    public DateTime? ModifiedBefore { get; set; }
    public string? NameContains { get; set; }

    public bool Matches(FileNode file)
    {
        if (MinSizeBytes.HasValue && file.LogicalSize < MinSizeBytes.Value) return false;
        if (MaxSizeBytes.HasValue && file.LogicalSize > MaxSizeBytes.Value) return false;
        if (Extensions.Count > 0 &&
            !Extensions.Contains(Path.GetExtension(file.Name))) return false;
        if (ModifiedAfter.HasValue && file.LastWriteTime < ModifiedAfter.Value) return false;
        if (ModifiedBefore.HasValue && file.LastWriteTime > ModifiedBefore.Value) return false;
        if (NameContains is not null &&
            !file.Name.Contains(NameContains, StringComparison.OrdinalIgnoreCase)) return false;
        return true;
    }

    /// <summary>Returns true for all non-FileNode nodes (e.g. directories always pass through for tree traversal).</summary>
    public bool Matches(ScanNode node) => node is FileNode f ? Matches(f) : true;
}
