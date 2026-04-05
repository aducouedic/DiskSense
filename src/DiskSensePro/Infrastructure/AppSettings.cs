using System.IO;
using System.Text.Json;

namespace DiskSensePro.Infrastructure;

public sealed class AppSettings
{
    private static readonly string SettingsPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "DiskSensePro", "settings.json");

    public string Theme { get; set; } = "Dark";
    public string Language { get; set; } = DetectLanguage();
    public long MaxHashSizeBytes { get; set; } = 10L * 1024 * 1024 * 1024;
    public int TopFilesCount { get; set; } = 100;

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
            }
        }
        catch (Exception ex)
        {
            AppLogger.Log.Warning(ex, "Settings load failed, using defaults");
        }
        return new AppSettings();
    }

    private static readonly JsonSerializerOptions _writeOptions = new() { WriteIndented = true };

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(this, _writeOptions));
        }
        catch (Exception ex)
        {
            AppLogger.Log.Warning(ex, "Failed to save settings");
        }
    }

    private static string DetectLanguage()
    {
        var culture = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
        return culture == "fr" ? "fr-FR" : "en-US";
    }
}
