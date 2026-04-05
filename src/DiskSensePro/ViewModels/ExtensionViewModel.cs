using CommunityToolkit.Mvvm.ComponentModel;
using DiskSensePro.Models;
using System.Collections.ObjectModel;

namespace DiskSensePro.ViewModels;

public partial class ExtensionViewModel : ViewModelBase
{
    [ObservableProperty] private ObservableCollection<ExtensionStat> _stats = [];

    public void Load(IEnumerable<ExtensionStat> stats)
        => Stats = new ObservableCollection<ExtensionStat>(stats);
}
