namespace Ak820Driver.Core.Settings;

/// <summary>Settings of the live modes that do not need music.</summary>
/// <param name="Enabled">A live mode is on.</param>
/// <param name="Mode">Name of the selected mode.</param>
/// <param name="Brightness">Brightness, 0..1.</param>
/// <param name="Palette">Name of the palette for key ripples.</param>
/// <param name="FocusMinutes">Length of the timer's focus phase.</param>
/// <param name="BreakMinutes">Length of the timer's break.</param>
public sealed record LiveSettings(
    bool Enabled = false,
    string Mode = "ambient",
    double Brightness = 1,
    string Palette = "classic",
    int FocusMinutes = 25,
    int BreakMinutes = 5)
{
    /// <summary>Off, screen colors selected, 25 minutes of focus and 5 of break.</summary>
    public static LiveSettings Default { get; } = new();
}
