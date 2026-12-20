using System.Diagnostics.CodeAnalysis;
using System.Numerics;

namespace Ak820Driver.Core.Hotkeys;

/// <summary>A key combination such as <c>Ctrl+Alt+Shift+M</c>.</summary>
public sealed record HotkeyGesture
{
    /// <summary>
    /// How many modifiers a hotkey needs. A global hotkey is taken away from every other program,
    /// so combinations like Ctrl+C must not be possible.
    /// </summary>
    public const int MinimumModifierCount = 2;

    private static readonly (HotkeyModifiers Modifier, string Name)[] ModifierNames =
    [
        (HotkeyModifiers.Control, "Ctrl"),
        (HotkeyModifiers.Alt, "Alt"),
        (HotkeyModifiers.Shift, "Shift"),
        (HotkeyModifiers.Windows, "Win"),
    ];

    private HotkeyGesture(HotkeyModifiers modifiers, int virtualKey)
    {
        Modifiers = modifiers;
        VirtualKey = virtualKey;
    }

    /// <summary>The modifier keys.</summary>
    public HotkeyModifiers Modifiers { get; }

    /// <summary>The Windows virtual key code of the last key.</summary>
    public int VirtualKey { get; }

    /// <summary>Builds a gesture if the key is supported and there are enough modifiers.</summary>
    /// <param name="modifiers">The modifier keys.</param>
    /// <param name="virtualKey">The Windows virtual key code.</param>
    /// <returns>The gesture, or null.</returns>
    public static HotkeyGesture? TryCreate(HotkeyModifiers modifiers, int virtualKey) =>
        BitOperations.PopCount((uint)modifiers) >= MinimumModifierCount && HotkeyKeys.NameOf(virtualKey) is not null
            ? new HotkeyGesture(modifiers, virtualKey)
            : null;

    /// <summary>Reads the text form written by <see cref="ToString"/>.</summary>
    /// <param name="text">For example <c>Ctrl+Alt+Shift+M</c>.</param>
    /// <param name="gesture">The gesture.</param>
    /// <returns>Whether the text was a valid gesture.</returns>
    public static bool TryParse(string? text, [NotNullWhen(true)] out HotkeyGesture? gesture)
    {
        gesture = null;
        var parts = (text ?? string.Empty).Split('+', StringSplitOptions.TrimEntries);
        var modifiers = HotkeyModifiers.None;
        foreach (var part in parts[..^1])
        {
            var modifier = ModifierNames.FirstOrDefault(candidate => candidate.Name.Equals(part, StringComparison.OrdinalIgnoreCase)).Modifier;
            if (modifier == HotkeyModifiers.None)
            {
                return false;
            }

            modifiers |= modifier;
        }

        gesture = HotkeyKeys.VirtualKeyOf(parts[^1]) is { } virtualKey ? TryCreate(modifiers, virtualKey) : null;
        return gesture is not null;
    }

    /// <inheritdoc />
    public override string ToString() =>
        string.Join('+', ModifierNames.Where(candidate => Modifiers.HasFlag(candidate.Modifier)).Select(candidate => candidate.Name).Append(HotkeyKeys.NameOf(VirtualKey)));
}
