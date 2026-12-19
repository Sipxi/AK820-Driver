using KeyPulse.Core.Settings;

namespace KeyPulse.Core.Tests.Settings;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "keypulse-settings-" + Guid.NewGuid().ToString("N"));

    private string SettingsPath => Path.Combine(directory, "settings.json");

    [Fact]
    public void Missing_file_gives_defaults()
    {
        Assert.Equal(AppSettings.Default, new SettingsStore(SettingsPath).Load());
    }

    [Fact]
    public void Saved_settings_load_back_unchanged()
    {
        var store = new SettingsStore(SettingsPath);
        var settings = AppSettings.Default with
        {
            Theme = "Light",
            StartWithWindows = true,
            Music = MusicSettings.Default with { Enabled = true, Effect = "ripple", Sensitivity = 1.75, FramesPerSecond = 60 },
        };

        store.Save(settings);

        Assert.Equal(settings, store.Load());
    }

    [Fact]
    public void Broken_file_gives_defaults_and_is_kept_aside()
    {
        Directory.CreateDirectory(directory);
        File.WriteAllText(SettingsPath, "{ not json");

        var settings = new SettingsStore(SettingsPath).Load();

        Assert.Equal(AppSettings.Default, settings);
        Assert.True(File.Exists(SettingsPath + ".broken"));
    }

    public void Dispose()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, recursive: true);
        }
    }
}
