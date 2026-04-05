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

    public static void ApplyTheme(string theme)
    {
        var dict = new ResourceDictionary
        {
            Source = new Uri($"/Resources/Themes/{theme}.xaml", UriKind.Relative)
        };
        Current.Resources.MergedDictionaries.Clear();
        Current.Resources.MergedDictionaries.Add(dict);
    }
}
