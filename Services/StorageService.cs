using System.IO;
using System.Text.Json;
using SeriesWatcher.Models;

namespace SeriesWatcher.Services;

public sealed class StorageService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly string _settingsPath;

    public StorageService()
        : this(Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "SeriesWatcher",
            "settings.json"))
    {
    }

    public StorageService(string settingsPath)
    {
        _settingsPath = settingsPath;
        var folder = Path.GetDirectoryName(settingsPath);
        if (!string.IsNullOrWhiteSpace(folder))
        {
            Directory.CreateDirectory(folder);
        }
    }

    public string SettingsPath => _settingsPath;

    public AppSettings Load()
    {
        if (!File.Exists(_settingsPath))
        {
            return new AppSettings();
        }

        try
        {
            var json = File.ReadAllText(_settingsPath);
            return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
        }
        catch
        {
            // Prefer backup over wiping the library after a corrupt write.
            var backup = _settingsPath + ".bak";
            if (File.Exists(backup))
            {
                try
                {
                    var json = File.ReadAllText(backup);
                    return JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
                }
                catch
                {
                    // fall through
                }
            }

            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        var folder = Path.GetDirectoryName(_settingsPath) ?? ".";
        Directory.CreateDirectory(folder);

        var tempPath = _settingsPath + ".tmp";
        var backupPath = _settingsPath + ".bak";

        File.WriteAllText(tempPath, json);

        if (File.Exists(_settingsPath))
        {
            File.Copy(_settingsPath, backupPath, overwrite: true);
        }

        File.Move(tempPath, _settingsPath, overwrite: true);
        // Keep a last-good copy even after the first save.
        File.Copy(_settingsPath, backupPath, overwrite: true);
    }
}
