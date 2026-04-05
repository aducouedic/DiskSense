using CommunityToolkit.Mvvm.ComponentModel;
using DiskSensePro.Models;
using System.Collections.ObjectModel;

namespace DiskSensePro.ViewModels;

public partial class FileListViewModel : ViewModelBase
{
    public ObservableCollection<FileNode> Files { get; } = [];

    [ObservableProperty] private FileNode? _selectedFile;

    public void Load(IEnumerable<FileNode> topFiles)
    {
        Files.Clear();
        foreach (var f in topFiles)
            Files.Add(f);
    }
}
