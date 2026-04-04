namespace DiskSensePro.Models;

public sealed class DiskScanResult
{
    public required DirectoryNode RootNode { get; init; }
    public long TotalLogicalSize => RootNode.CumulativeSize;
    public long TotalAllocatedSize => RootNode.CumulativeAllocatedSize;
    public int TotalFileCount => RootNode.FileCount;
    public int TotalDirectoryCount => RootNode.DirectoryCount;
    public List<ExtensionStat> ExtensionStats { get; init; } = [];
    public List<DuplicateGroup> DuplicateGroups { get; init; } = [];
    public List<ScanError> Errors { get; init; } = [];
    public List<FileNode> TopFiles { get; init; } = [];   // top 100 by LogicalSize
}
