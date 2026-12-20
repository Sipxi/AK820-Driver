using Ak820Driver.Core.Hotkeys;

namespace Ak820Driver.Core.Settings;

/// <summary>Global hotkey settings. Gestures are stored as text, for example <c>Ctrl+Alt+Shift+M</c>.</summary>
/// <param name="Enabled">Global hotkeys are on.</param>
/// <param name="ToggleMusic">Gesture that turns music mode on or off.</param>
/// <param name="NextEffect">Gesture that selects the next effect.</param>
/// <param name="NextPalette">Gesture that selects the next palette.</param>
/// <param name="BrightnessUp">Gesture that makes music lighting brighter.</param>
/// <param name="BrightnessDown">Gesture that makes music lighting darker.</param>
public sealed record HotkeySettings(
    bool Enabled = true,
    string ToggleMusic = "Ctrl+Alt+Shift+M",
    string NextEffect = "Ctrl+Alt+Shift+E",
    string NextPalette = "Ctrl+Alt+Shift+P",
    string BrightnessUp = "Ctrl+Alt+Shift+Up",
    string BrightnessDown = "Ctrl+Alt+Shift+Down")
{
    /// <summary>Hotkeys on. Three modifiers, because Ctrl+Alt is AltGr and types characters on many layouts.</summary>
    public static HotkeySettings Default { get; } = new();

    /// <summary>The gesture of an action; a stored text that is not a valid gesture gives the default one.</summary>
    /// <param name="action">The action.</param>
    /// <returns>The gesture.</returns>
    public HotkeyGesture GestureFor(HotkeyAction action)
    {
        if (HotkeyGesture.TryParse(TextFor(action), out var gesture) || HotkeyGesture.TryParse(Default.TextFor(action), out gesture))
        {
            return gesture;
        }

        throw new InvalidOperationException($"The default hotkey of {action} is not valid.");
    }

    private string TextFor(HotkeyAction action) => action switch
    {
        HotkeyAction.ToggleMusic => ToggleMusic,
        HotkeyAction.NextEffect => NextEffect,
        HotkeyAction.NextPalette => NextPalette,
        HotkeyAction.BrightnessUp => BrightnessUp,
        HotkeyAction.BrightnessDown => BrightnessDown,
        _ => throw new ArgumentOutOfRangeException(nameof(action), action, null),
    };
}
