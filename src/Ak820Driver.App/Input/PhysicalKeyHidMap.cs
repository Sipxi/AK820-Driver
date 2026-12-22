using Avalonia.Input;

namespace Ak820Driver.App.Input;

/// <summary>
/// Maps Avalonia's physical keys (positions, whatever the Windows layout) to HID keyboard usages, so a
/// recorded macro presses the same physical keys on the keyboard.
/// </summary>
public static class PhysicalKeyHidMap
{
    private static readonly Dictionary<PhysicalKey, byte> UsageByKey = Build();

    /// <summary>Looks up a key.</summary>
    /// <param name="key">The physical key.</param>
    /// <param name="hidUsage">Its HID usage.</param>
    /// <returns>False for keys without a usage here.</returns>
    public static bool TryGetHidUsage(PhysicalKey key, out byte hidUsage) => UsageByKey.TryGetValue(key, out hidUsage);

    private static Dictionary<PhysicalKey, byte> Build()
    {
        var map = new Dictionary<PhysicalKey, byte>();
        for (var letter = 0; letter < 26; letter++)
        {
            map[PhysicalKey.A + letter] = (byte)(0x04 + letter);
        }

        for (var digit = 1; digit <= 9; digit++)
        {
            map[PhysicalKey.Digit1 + digit - 1] = (byte)(0x1E + digit - 1);
        }

        for (var function = 0; function < 12; function++)
        {
            map[PhysicalKey.F1 + function] = (byte)(0x3A + function);
        }

        (PhysicalKey Key, byte Usage)[] others =
        [
            (PhysicalKey.Digit0, 0x27), (PhysicalKey.Enter, 0x28), (PhysicalKey.Escape, 0x29), (PhysicalKey.Backspace, 0x2A),
            (PhysicalKey.Tab, 0x2B), (PhysicalKey.Space, 0x2C), (PhysicalKey.Minus, 0x2D), (PhysicalKey.Equal, 0x2E),
            (PhysicalKey.BracketLeft, 0x2F), (PhysicalKey.BracketRight, 0x30), (PhysicalKey.Backslash, 0x31),
            (PhysicalKey.Semicolon, 0x33), (PhysicalKey.Quote, 0x34), (PhysicalKey.Backquote, 0x35), (PhysicalKey.Comma, 0x36),
            (PhysicalKey.Period, 0x37), (PhysicalKey.Slash, 0x38), (PhysicalKey.CapsLock, 0x39),
            (PhysicalKey.PrintScreen, 0x46), (PhysicalKey.ScrollLock, 0x47), (PhysicalKey.Pause, 0x48), (PhysicalKey.Insert, 0x49),
            (PhysicalKey.Home, 0x4A), (PhysicalKey.PageUp, 0x4B), (PhysicalKey.Delete, 0x4C), (PhysicalKey.End, 0x4D),
            (PhysicalKey.PageDown, 0x4E), (PhysicalKey.ArrowRight, 0x4F), (PhysicalKey.ArrowLeft, 0x50), (PhysicalKey.ArrowDown, 0x51),
            (PhysicalKey.ArrowUp, 0x52), (PhysicalKey.ContextMenu, 0x65),
            (PhysicalKey.ControlLeft, 0xE0), (PhysicalKey.ShiftLeft, 0xE1), (PhysicalKey.AltLeft, 0xE2), (PhysicalKey.MetaLeft, 0xE3),
            (PhysicalKey.ControlRight, 0xE4), (PhysicalKey.ShiftRight, 0xE5), (PhysicalKey.AltRight, 0xE6), (PhysicalKey.MetaRight, 0xE7),
        ];
        foreach (var (key, usage) in others)
        {
            map[key] = usage;
        }

        return map;
    }
}
