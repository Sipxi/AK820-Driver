using Ak820Driver.Core.Profiles;
using Ak820Driver.Core.Settings;

namespace Ak820Driver.Core.Tests.Settings;

public sealed class SettingsStoreTests : IDisposable
{
    private readonly string directory = Path.Combine(Path.GetTempPath(), "ak820driver-settings-" + Guid.NewGuid().ToString("N"));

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
            Music = MusicSettings.Default with { Enabled = true, Effect = "ripple", Sensitivity = 1.75, FramesPerSecond = 60, Palette = "lofi", Background = 0.4 },
            Hotkeys = new HotkeySettings(Enabled: false, ToggleMusic: "Ctrl+Win+F9"),
            Live = new LiveSettings(Enabled: true, Mode: "timer", FocusMinutes: 50),
            Macros = new MacroSettings(new Dictionary<int, string> { [0] = "Q W E", [5] = "Подпись" }),
            Profiles = new AppProfileSettings(true, [new AppProfileRule("game", new ProfileLighting(LightingSource.Live, "ripples", "lofi"))]),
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

    [Fact]
    public void Settings_with_unknown_fields_from_other_versions_still_load()
    {
        Directory.CreateDirectory(directory);
        File.WriteAllText(SettingsPath, """
            {"theme":"Light","startWithWindows":false,"startMinimized":false,"darkOnPress":true,
             "music":{"enabled":true,"effect":"vu","sensitivity":1.5,"releaseMilliseconds":180,"brightness":1,"framesPerSecond":30}}
            """);

        var settings = new SettingsStore(SettingsPath).Load();

        Assert.Equal("Light", settings.Theme);
        Assert.Equal("vu", settings.Music.Effect);
        Assert.Equal(HotkeySettings.Default, settings.Hotkeys);
        Assert.Equal(LiveSettings.Default, settings.Live);
        Assert.Equal(AppProfileSettings.Default, settings.Profiles);
    }
}
