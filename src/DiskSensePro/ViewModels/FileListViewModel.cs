using CommunityToolkit.Mvvm.ComponentModel;
using DiskSensePro.Models;
using System.Collections.ObjectModel;

namespace DiskSensePro.ViewModels;

public partial class FileListViewModel : ViewModelBase
{
    [ObservableProperty] private ObservableCollection<FileNode> _files = [];
    [ObservableProperty] private FileNode? _selectedFile;

    public void Load(IEnumerable<FileNode> topFiles)
    {
        Files = new ObservableCollection<FileNode>(topFiles);
    }
}
