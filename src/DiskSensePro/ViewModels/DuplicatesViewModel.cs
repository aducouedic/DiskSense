using CommunityToolkit.Mvvm.ComponentModel;
using DiskSensePro.Models;
using System.Collections.ObjectModel;

namespace DiskSensePro.ViewModels;

public partial class DuplicatesViewModel : ViewModelBase
{
    [ObservableProperty] private ObservableCollection<DuplicateGroup> _groups = [];
    [ObservableProperty] private long _totalWastedSpace;

    public void Load(IEnumerable<DuplicateGroup> groups)
    {
        var list = groups.ToList();
        Groups = new ObservableCollection<DuplicateGroup>(list);
        TotalWastedSpace = list.Sum(g => g.WastedSpace);
    }
}
