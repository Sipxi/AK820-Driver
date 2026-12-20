namespace Ak820Driver.Core.Input;

/// <summary>
/// Maps Windows virtual-key codes (as a low-level keyboard hook reports them, with left and right
/// modifiers distinguished) to HID keyboard usages, which is how the layout identifies keys.
/// </summary>
public static class VirtualKeyMap
{
    private static readonly Dictionary<int, int> HidUsageByVirtualKey = Build();

    /// <summary>Looks up the HID usage of a virtual key.</summary>
    /// <param name="virtualKey">The VK_ code.</param>
    /// <param name="hidUsage">The HID keyboard usage.</param>
    /// <returns>Whether the key is on an ANSI 75% board.</returns>
    public static bool TryGetHidUsage(int virtualKey, out int hidUsage) =>
        HidUsageByVirtualKey.TryGetValue(virtualKey, out hidUsage);

    private static Dictionary<int, int> Build()
    {
        var map = new Dictionary<int, int>();
        for (var letter = 0; letter < 26; letter++)
        {
            map[0x41 + letter] = 0x04 + letter;
        }

        for (var digit = 1; digit <= 9; digit++)
        {
            map[0x30 + digit] = 0x1E + digit - 1;
        }

        for (var function = 0; function < 12; function++)
        {
            map[0x70 + function] = 0x3A + function;
        }

        (int VirtualKey, int HidUsage)[] others =
        [
            (0x30, 0x27), // 0
            (0x0D, 0x28), // Enter
            (0x1B, 0x29), // Esc
            (0x08, 0x2A), // Backspace
            (0x09, 0x2B), // Tab
            (0x20, 0x2C), // Space
            (0xBD, 0x2D), // - _
            (0xBB, 0x2E), // = +
            (0xDB, 0x2F), // [ {
            (0xDD, 0x30), // ] }
            (0xDC, 0x31), // \ |
            (0xBA, 0x33), // ; :
            (0xDE, 0x34), // ' "
            (0xC0, 0x35), // ` ~
            (0xBC, 0x36), // , <
            (0xBE, 0x37), // . >
            (0xBF, 0x38), // / ?
            (0x14, 0x39), // Caps Lock
            (0x24, 0x4A), // Home
            (0x21, 0x4B), // Page Up
            (0x2E, 0x4C), // Delete
            (0x22, 0x4E), // Page Down
            (0x27, 0x4F), // Right
            (0x25, 0x50), // Left
            (0x28, 0x51), // Down
            (0x26, 0x52), // Up
            (0xA2, 0xE0), // Left Ctrl
            (0xA0, 0xE1), // Left Shift
            (0xA4, 0xE2), // Left Alt
            (0x5B, 0xE3), // Left Win
            (0xA3, 0xE4), // Right Ctrl
            (0xA1, 0xE5), // Right Shift
            (0xA5, 0xE6), // Right Alt
        ];
        foreach (var (virtualKey, hidUsage) in others)
        {
            map[virtualKey] = hidUsage;
        }

        return map;
    }
}
