using CommunityToolkit.Mvvm.ComponentModel;
using DiskSensePro.Models;
using System.Collections.ObjectModel;

namespace DiskSensePro.ViewModels;

public partial class ExtensionViewModel : ViewModelBase
{
    public ObservableCollection<ExtensionStat> Stats { get; } = [];

    public void Load(IEnumerable<ExtensionStat> stats)
    {
        Stats.Clear();
        foreach (var s in stats)
            Stats.Add(s);
    }
}
