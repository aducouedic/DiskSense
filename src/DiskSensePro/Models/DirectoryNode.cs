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
        ArgumentNullException.ThrowIfNull(child);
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
        else
        {
            throw new ArgumentOutOfRangeException(nameof(child),
                $"Unsupported ScanNode subtype: {child.GetType().Name}");
        }
    }

    public void SortChildrenBySize()
    {
        var stack = new Stack<DirectoryNode>();
        stack.Push(this);
        while (stack.Count > 0)
        {
            var node = stack.Pop();
            node.Children.Sort((a, b) =>
            {
                long sizeA = a is DirectoryNode da ? da.CumulativeSize : a.LogicalSize;
                long sizeB = b is DirectoryNode db ? db.CumulativeSize : b.LogicalSize;
                return sizeB.CompareTo(sizeA);
            });
            foreach (var child in node.Children.OfType<DirectoryNode>())
                stack.Push(child);
        }
    }
}
