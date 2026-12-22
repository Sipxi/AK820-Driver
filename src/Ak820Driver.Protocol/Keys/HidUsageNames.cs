namespace Ak820Driver.Protocol.Keys;

/// <summary>
/// Names of HID keyboard usages that an ANSI 75 % board has no key for but its Fn layer can send
/// (USB HID Usage Tables, keyboard page 0x07).
/// </summary>
public static class HidUsageNames
{
    private static readonly Dictionary<int, string> Names = BuildNames();

    /// <summary>The name of a usage, or null when it is not in this table.</summary>
    /// <param name="usage">The HID usage.</param>
    /// <returns>The name, or null.</returns>
    public static string? Find(int usage) => Names.GetValueOrDefault(usage);

    private static Dictionary<int, string> BuildNames()
    {
        var names = new Dictionary<int, string>
        {
            [0x32] = "Non-US #",
            [0x46] = "PrtSc",
            [0x47] = "ScrLk",
            [0x48] = "Pause",
            [0x49] = "Insert",
            [0x4A] = "Home",
            [0x4D] = "End",
            [0x53] = "NumLock",
            [0x54] = "Num /",
            [0x55] = "Num *",
            [0x56] = "Num -",
            [0x57] = "Num +",
            [0x58] = "Num Enter",
            [0x62] = "Num 0",
            [0x63] = "Num .",
            [0x64] = "Non-US \\",
            [0x65] = "Menu",
        };
        for (var digit = 1; digit <= 9; digit++)
        {
            names[0x58 + digit] = $"Num {digit}";
        }

        for (var functionKey = 13; functionKey <= 24; functionKey++)
        {
            names[0x68 + functionKey - 13] = $"F{functionKey}";
        }

        return names;
    }
}
