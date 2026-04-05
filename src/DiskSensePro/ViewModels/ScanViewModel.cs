using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSensePro.Application;
using DiskSensePro.Core;
using DiskSensePro.Infrastructure;
using DiskSensePro.Models;

namespace DiskSensePro.ViewModels;

public partial class ScanViewModel : ViewModelBase
{
    private CancellationTokenSource? _cts;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(CancelScanCommand))]
    private bool _isScanning;
    [ObservableProperty] private string _statusText = string.Empty;
    [ObservableProperty] private int _filesScanned;
    [ObservableProperty] private int _directoriesScanned;
    [ObservableProperty] private long _bytesScanned;
    [ObservableProperty] private double _filesPerSecond;
    [ObservableProperty] private bool _isHashingPhase;
    [ObservableProperty] private ScanSession? _currentSession;

    public event Action<ScanSession>? ScanCompleted;

    [RelayCommand(CanExecute = nameof(CanScan))]
    private async Task ScanAsync(string rootPath)
    {
        _cts?.Dispose();
        _cts = new CancellationTokenSource();
        IsScanning = true;
        StatusText = "Scanning...";
        FilesScanned = 0; DirectoriesScanned = 0; BytesScanned = 0;

        var progress = new Progress<ScanProgress>(p =>
        {
            FilesScanned = p.FilesScanned;
            DirectoriesScanned = p.DirectoriesScanned;
            BytesScanned = p.BytesScanned;
            FilesPerSecond = p.FilesPerSecond;
            IsHashingPhase = p.IsHashingPhase;
            var path = p.CurrentPath ?? string.Empty;
            StatusText = p.IsHashingPhase
                ? $"Hashing... {p.FilesScanned} files"
                : $"{p.FilesScanned:N0} files, {p.DirectoriesScanned:N0} dirs — {path[..Math.Min(60, path.Length)]}";
        });

        try
        {
            var fs = new RealFileSystem();
            var guard = new SymlinkGuard();
            var errorCollector = new ErrorCollector();
            var engine = new FallbackScanner(fs, guard, errorCollector);
            var hasher = new FileHasher(errorCollector);
            var orchestrator = new ScanOrchestrator(engine, hasher);

            var session = await orchestrator.ScanAsync(rootPath, progress, _cts.Token);
            CurrentSession = session;
            StatusText = $"Done — {session.Result!.TotalFileCount:N0} files, " +
                         $"{session.Result.TotalDirectoryCount:N0} dirs in {session.Duration.TotalSeconds:F1}s";
            ScanCompleted?.Invoke(session);
        }
        catch (OperationCanceledException)
        {
            StatusText = "Scan cancelled.";
        }
        catch (Exception ex)
        {
            AppLogger.Log.Error(ex, "Scan failed for {Path}", rootPath);
            StatusText = $"Error: {ex.Message}";
        }
        finally
        {
            IsScanning = false;
            _cts?.Dispose();
            _cts = null;
        }
    }

    [RelayCommand(CanExecute = nameof(IsScanning))]
    private void CancelScan() => _cts?.Cancel();

    private bool CanScan(string _) => !IsScanning;
}
