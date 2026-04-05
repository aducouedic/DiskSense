using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSensePro.Models;
using Microsoft.Win32;

namespace DiskSensePro.ViewModels;

public partial class MainViewModel : ViewModelBase
{
    public ScanViewModel Scan { get; } = new();
    public FileListViewModel FileList { get; } = new();
    public ExtensionViewModel Extensions { get; } = new();
    public DuplicatesViewModel Duplicates { get; } = new();
    public SettingsViewModel Settings { get; } = new();

    [ObservableProperty] private TreeNodeViewModel? _rootNode;
    [ObservableProperty] private TreeNodeViewModel? _selectedNode;
    [ObservableProperty] private ScanNode? _detailsNode;
    [ObservableProperty] private string _selectedPath = string.Empty;

    public MainViewModel()
    {
        Scan.ScanCompleted += OnScanCompleted;
    }

    [RelayCommand]
    private void BrowseFolder()
    {
        var dialog = new OpenFolderDialog { Title = "Select folder to scan" };
        if (dialog.ShowDialog() == true)
            SelectedPath = dialog.FolderName;
    }

    [RelayCommand]
    private async Task StartScan()
    {
        if (!string.IsNullOrWhiteSpace(SelectedPath))
            await Scan.ScanCommand.ExecuteAsync(SelectedPath);
    }

    private void OnScanCompleted(ScanSession session)
    {
        var result = session.Result!;
        RootNode = new TreeNodeViewModel(result.RootNode);
        RootNode.IsExpanded = true;
        FileList.Load(result.TopFiles);
        Extensions.Load(result.ExtensionStats);
        Duplicates.Load(result.DuplicateGroups);
    }

    partial void OnSelectedNodeChanged(TreeNodeViewModel? value)
    {
        DetailsNode = value?.Node;
    }
}
