using CommunityToolkit.Mvvm.ComponentModel;
using DiskSensePro.Models;
using System.Collections.ObjectModel;

namespace DiskSensePro.ViewModels;

public partial class TreeNodeViewModel : ViewModelBase
{
    public ScanNode Node { get; }
    public string Name => Node.Name;
    public long Size => Node is DirectoryNode d ? d.CumulativeSize : Node.LogicalSize;
    public long AllocatedSize => Node is DirectoryNode d ? d.CumulativeAllocatedSize : Node.AllocatedSize;
    public bool IsDirectory => Node is DirectoryNode;
    public string SizeDisplay => FormatSize(Size);
    public string Icon => IsDirectory ? "📁" : "📄";
    public ObservableCollection<TreeNodeViewModel> Children { get; } = [];

    [ObservableProperty] private bool _isExpanded;

    public TreeNodeViewModel(ScanNode node)
    {
        Node = node;
        if (node is DirectoryNode dir)
        {
            foreach (var child in dir.Children)
                Children.Add(new TreeNodeViewModel(child));
        }
    }

    private static string FormatSize(long bytes) => bytes switch
    {
        < 1024 => $"{bytes} B",
        < 1024 * 1024 => $"{bytes / 1024.0:F1} KB",
        < 1024L * 1024 * 1024 => $"{bytes / (1024.0 * 1024):F1} MB",
        _ => $"{bytes / (1024.0 * 1024 * 1024):F2} GB"
    };
}
