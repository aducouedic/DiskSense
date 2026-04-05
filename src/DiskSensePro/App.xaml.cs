using DiskSensePro.Infrastructure;
using System.Windows;

namespace DiskSensePro;

public partial class App : System.Windows.Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        AppLogger.Initialize();
        AppLogger.Log.Information("DiskSense Pro started");
    }

    protected override void OnExit(ExitEventArgs e)
    {
        AppLogger.Log.Information("DiskSense Pro exiting");
        Serilog.Log.CloseAndFlush();
        base.OnExit(e);
    }

    private static readonly HashSet<string> _validThemes = ["Dark", "Light"];

    public static void ApplyTheme(string theme)
    {
        if (!_validThemes.Contains(theme))
            theme = "Dark";
        var dict = new ResourceDictionary
        {
            Source = new Uri($"/Resources/Themes/{theme}.xaml", UriKind.Relative)
        };
        Current.Resources.MergedDictionaries.Clear();
        Current.Resources.MergedDictionaries.Add(dict);
    }
}
