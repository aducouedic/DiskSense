using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using DiskSensePro.Infrastructure;

namespace DiskSensePro.ViewModels;

public partial class SettingsViewModel : ViewModelBase
{
    private readonly AppSettings _settings = AppSettings.Load();

    [ObservableProperty] private bool _isDarkTheme;

    public SettingsViewModel()
    {
        IsDarkTheme = _settings.Theme == "Dark";
    }

    [RelayCommand]
    private void ToggleTheme()
    {
        IsDarkTheme = !IsDarkTheme;
        _settings.Theme = IsDarkTheme ? "Dark" : "Light";
        _settings.Save();
        App.ApplyTheme(_settings.Theme);
    }
}
