using System.Text.Json;

namespace Ak820Driver.Core.Settings;

/// <summary>
/// Reads and writes <see cref="AppSettings"/> as JSON. A missing or unreadable file gives the
/// defaults; an unreadable one is kept aside as <c>.broken</c> instead of being overwritten.
/// </summary>
/// <param name="path">The settings file, e.g. <c>%APPDATA%\AK820ProDriver\settings.json</c>.</param>
public sealed class SettingsStore(string path)
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    /// <summary>Loads the settings, falling back to defaults.</summary>
    /// <returns>The stored settings, or <see cref="AppSettings.Default"/>.</returns>
    public AppSettings Load()
    {
        if (!File.Exists(path))
        {
            return AppSettings.Default;
        }

        try
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), SerializerOptions);
            return settings is { Music: not null, Hotkeys: not null, Live: not null } ? settings : AppSettings.Default;
        }
        catch (JsonException)
        {
            File.Copy(path, path + ".broken", overwrite: true);
            return AppSettings.Default;
        }
    }

    /// <summary>Writes the settings atomically: a temporary file is written, then moved over the old one.</summary>
    /// <param name="settings">The settings to save.</param>
    public void Save(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        var temporaryPath = path + ".tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(settings, SerializerOptions));
        File.Move(temporaryPath, path, overwrite: true);
    }
}
