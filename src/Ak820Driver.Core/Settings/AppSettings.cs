namespace Ak820Driver.Core.Settings;

/// <summary>Everything the app remembers between runs.</summary>
/// <param name="Theme">"Dark" or "Light".</param>
/// <param name="StartWithWindows">Start AK820 Pro Driver when the user signs in.</param>
/// <param name="StartMinimized">Start hidden in the tray.</param>
/// <param name="Music">Music mode settings.</param>
public sealed record AppSettings(string Theme, bool StartWithWindows, bool StartMinimized, MusicSettings Music)
{
    /// <summary>Dark theme, no autostart, music off with neutral tuning.</summary>
    public static AppSettings Default { get; } = new("Dark", false, false, MusicSettings.Default);

    /// <summary>Global hotkeys. Files written before hotkeys existed get the defaults.</summary>
    public HotkeySettings Hotkeys { get; init; } = HotkeySettings.Default;

    /// <summary>Live modes without music. Files written before they existed get the defaults.</summary>
    public LiveSettings Live { get; init; } = LiveSettings.Default;

    /// <summary>Screen page settings.</summary>
    public ScreenSettings Screen { get; init; } = ScreenSettings.Default;

    /// <summary>Macro names.</summary>
    public MacroSettings Macros { get; init; } = MacroSettings.Default;

    /// <summary>Lighting per program.</summary>
    public AppProfileSettings Profiles { get; init; } = AppProfileSettings.Default;
}

/// <summary>Music mode settings.</summary>
/// <param name="Enabled">Music mode is on.</param>
/// <param name="Effect">Name of the selected effect.</param>
/// <param name="Sensitivity">Analyzer sensitivity.</param>
/// <param name="ReleaseMilliseconds">How long lights take to fall back.</param>
/// <param name="Brightness">Effect brightness, 0..1.</param>
/// <param name="FramesPerSecond">Render rate.</param>
/// <param name="Palette">Name of the color palette.</param>
/// <param name="Background">Background glow, 0..1.</param>
public sealed record MusicSettings(
    bool Enabled,
    string Effect,
    double Sensitivity,
    double ReleaseMilliseconds,
    double Brightness,
    int FramesPerSecond,
    string Palette = "classic",
    double Background = 0)
{
    /// <summary>Music off, spectrum effect, neutral tuning, 30 FPS, classic colors, no background.</summary>
    public static MusicSettings Default { get; } = new(false, "spectrum", 1, 180, 1, 30);
}
