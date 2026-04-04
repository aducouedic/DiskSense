namespace DiskSensePro.Models;

public sealed class DirectoryNode : ScanNode
{
    public long CumulativeSize { get; set; }
    public long CumulativeAllocatedSize { get; set; }
    public int FileCount { get; set; }
    public int DirectoryCount { get; set; }
    public int MaxDepth { get; set; }
    public List<ScanNode> Children { get; } = [];

    public void AddChild(ScanNode child)
    {
        Children.Add(child);
        if (child is FileNode f)
        {
            CumulativeSize += f.LogicalSize;
            CumulativeAllocatedSize += f.AllocatedSize;
            FileCount++;
        }
        else if (child is DirectoryNode d)
        {
            CumulativeSize += d.CumulativeSize;
            CumulativeAllocatedSize += d.CumulativeAllocatedSize;
            FileCount += d.FileCount;
            DirectoryCount += d.DirectoryCount + 1;
        }
    }

    public void SortChildrenBySize()
    {
        Children.Sort((a, b) =>
        {
            long sizeA = a is DirectoryNode da ? da.CumulativeSize : a.LogicalSize;
            long sizeB = b is DirectoryNode db ? db.CumulativeSize : b.LogicalSize;
            return sizeB.CompareTo(sizeA);
        });
        foreach (var child in Children.OfType<DirectoryNode>())
            child.SortChildrenBySize();
    }
}
