namespace KeyPulse.Core.Settings;

/// <summary>Everything the app remembers between runs.</summary>
/// <param name="Theme">"Dark" or "Light".</param>
/// <param name="StartWithWindows">Start KeyPulse when the user signs in.</param>
/// <param name="StartMinimized">Start hidden in the tray.</param>
/// <param name="Music">Music mode settings.</param>
/// <param name="DarkOnPress">The dark-on-press typing effect is on.</param>
public sealed record AppSettings(string Theme, bool StartWithWindows, bool StartMinimized, MusicSettings Music, bool DarkOnPress = false)
{
    /// <summary>Dark theme, no autostart, music off with neutral tuning.</summary>
    public static AppSettings Default { get; } = new("Dark", false, false, MusicSettings.Default);
}

/// <summary>Music mode settings.</summary>
/// <param name="Enabled">Music mode is on.</param>
/// <param name="Effect">Name of the selected effect.</param>
/// <param name="Sensitivity">Analyzer sensitivity.</param>
/// <param name="ReleaseMilliseconds">How long lights take to fall back.</param>
/// <param name="Brightness">Effect brightness, 0..1.</param>
/// <param name="FramesPerSecond">Render rate.</param>
public sealed record MusicSettings(bool Enabled, string Effect, double Sensitivity, double ReleaseMilliseconds, double Brightness, int FramesPerSecond)
{
    /// <summary>Music off, spectrum effect, neutral tuning, 30 FPS.</summary>
    public static MusicSettings Default { get; } = new(false, "spectrum", 1, 180, 1, 30);
}
