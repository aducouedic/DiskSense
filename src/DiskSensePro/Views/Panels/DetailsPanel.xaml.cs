using DiskSensePro.Models;
using System.Windows;
using System.Windows.Controls;

namespace DiskSensePro.Views.Panels;

public partial class DetailsPanel : UserControl
{
    public DetailsPanel() => InitializeComponent();

    private void OpenFolder_Click(object sender, RoutedEventArgs e)
    {
        var path = GetSelectedPath();
        if (path is null) return;
        System.Diagnostics.Process.Start("explorer.exe", $"/select,\"{path}\"");
    }

    private void CopyPath_Click(object sender, RoutedEventArgs e)
    {
        var path = GetSelectedPath();
        if (path is not null) Clipboard.SetText(path);
    }

    private void Delete_Click(object sender, RoutedEventArgs e)
    {
        var path = GetSelectedPath();
        if (path is null) return;
        var confirm = MessageBox.Show(
            $"Permanently delete?\n\n{path}",
            "Confirm deletion",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);
        if (confirm != MessageBoxResult.Yes) return;
        try
        {
            if (System.IO.File.Exists(path)) System.IO.File.Delete(path);
            else if (System.IO.Directory.Exists(path)) System.IO.Directory.Delete(path, recursive: true);
            // Notify ViewModel to clear selection
            if (System.Windows.Window.GetWindow(this)?.DataContext is ViewModels.MainViewModel vm)
            {
                vm.SelectedNode = null;
                vm.DetailsNode = null;
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Delete failed: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }

    private string? GetSelectedPath() => DataContext is ScanNode node ? node.FullPath : null;
}
