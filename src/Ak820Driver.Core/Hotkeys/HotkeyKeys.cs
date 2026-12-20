namespace Ak820Driver.Core.Hotkeys;

/// <summary>The keys a hotkey can end with. Punctuation is left out: its key codes depend on the keyboard layout.</summary>
public static class HotkeyKeys
{
    private static readonly Dictionary<string, int> VirtualKeysByName = BuildVirtualKeys();
    private static readonly Dictionary<int, string> NamesByVirtualKey = VirtualKeysByName.ToDictionary(pair => pair.Value, pair => pair.Key);

    /// <summary>Finds the Windows virtual key code of a key name.</summary>
    /// <param name="name">For example <c>M</c>, <c>F5</c> or <c>Up</c>; case does not matter.</param>
    /// <returns>The key code, or null for an unsupported key.</returns>
    public static int? VirtualKeyOf(string name) => VirtualKeysByName.TryGetValue(name, out var virtualKey) ? virtualKey : null;

    /// <summary>Finds the name of a Windows virtual key code.</summary>
    /// <param name="virtualKey">The key code.</param>
    /// <returns>The name, or null for an unsupported key.</returns>
    public static string? NameOf(int virtualKey) => NamesByVirtualKey.GetValueOrDefault(virtualKey);

    private static Dictionary<string, int> BuildVirtualKeys()
    {
        var keys = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase)
        {
            ["Space"] = 0x20,
            ["PageUp"] = 0x21,
            ["PageDown"] = 0x22,
            ["End"] = 0x23,
            ["Home"] = 0x24,
            ["Left"] = 0x25,
            ["Up"] = 0x26,
            ["Right"] = 0x27,
            ["Down"] = 0x28,
            ["Insert"] = 0x2D,
            ["Delete"] = 0x2E,
        };
        for (var key = '0'; key <= '9'; key++)
        {
            keys[key.ToString()] = key;
        }

        for (var key = 'A'; key <= 'Z'; key++)
        {
            keys[key.ToString()] = key;
        }

        const int f1 = 0x70;
        for (var number = 1; number <= 24; number++)
        {
            keys[$"F{number}"] = f1 + number - 1;
        }

        return keys;
    }
}
