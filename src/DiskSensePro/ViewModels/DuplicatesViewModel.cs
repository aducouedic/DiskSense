using CommunityToolkit.Mvvm.ComponentModel;
using DiskSensePro.Models;
using System.Collections.ObjectModel;

namespace DiskSensePro.ViewModels;

public partial class DuplicatesViewModel : ViewModelBase
{
    public ObservableCollection<DuplicateGroup> Groups { get; } = [];
    [ObservableProperty] private long _totalWastedSpace;

    public void Load(IEnumerable<DuplicateGroup> groups)
    {
        Groups.Clear();
        long wasted = 0;
        foreach (var g in groups)
        {
            Groups.Add(g);
            wasted += g.WastedSpace;
        }
        TotalWastedSpace = wasted;
    }
}
