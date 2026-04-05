using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSensePro.Application;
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
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(StartScanCommand))]
    private string _selectedPath = string.Empty;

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

    [RelayCommand(CanExecute = nameof(CanStartScan))]
    private async Task StartScan()
    {
        await Scan.ScanCommand.ExecuteAsync(SelectedPath);
    }

    private bool CanStartScan() => !string.IsNullOrWhiteSpace(SelectedPath) && !Scan.IsScanning;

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

    [RelayCommand]
    private async Task Export()
    {
        if (Scan.CurrentSession?.Result is null) return;
        var dialog = new SaveFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv|JSON files (*.json)|*.json",
            DefaultExt = ".csv"
        };
        if (dialog.ShowDialog() != true) return;
        var path = dialog.FileName;
        try
        {
            if (path.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
                await ReportExporter.ExportJsonAsync(Scan.CurrentSession.Result, path);
            else
                await ReportExporter.ExportCsvAsync(Scan.CurrentSession.Result, path);
        }
        catch (Exception ex)
        {
            Infrastructure.AppLogger.Log.Error(ex, "Export failed to {Path}", path);
            Scan.StatusText = $"Export failed: {ex.Message}";
        }
    }
}
