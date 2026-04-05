using DiskSensePro.ViewModels;
using System.Windows;
using System.Windows.Controls;

namespace DiskSensePro.Views.Panels;

public partial class TreePanel : UserControl
{
    public TreePanel() => InitializeComponent();

    private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
    {
        if (DataContext is MainViewModel vm && e.NewValue is TreeNodeViewModel node)
            vm.SelectedNode = node;
    }
}
