namespace Ak820Driver.Protocol.Keys;

/// <summary>
/// Readable names for key actions, from the official driver's tables <c>kA</c>, <c>AA</c> and the
/// function list (RESEARCH_NOTES §13), translated from Chinese.
/// </summary>
public static class KeyActionNames
{
    /// <summary>The firmware function that resets the keyboard to factory settings. Never assign it.</summary>
    public const int FactoryResetFunction = 1;

    private static readonly string[] ModifierNames = ["L-Ctrl", "L-Shift", "L-Alt", "L-Win", "R-Ctrl", "R-Shift", "R-Alt", "R-Win"];

    private const int FirstModifierUsage = 0xE0;

    private static readonly Dictionary<(int Kind, int Value), string> MouseNames = new()
    {
        [(1, 1)] = "Mouse left",
        [(1, 2)] = "Mouse right",
        [(1, 4)] = "Mouse middle",
        [(1, 8)] = "Mouse back",
        [(1, 16)] = "Mouse forward",
        [(3, 1)] = "Wheel up",
        [(3, 255)] = "Wheel down",
    };

    private static readonly Dictionary<int, string> ConsumerNames = new()
    {
        [0xB5] = "Next track",
        [0xB6] = "Previous track",
        [0xB7] = "Stop",
        [0xCD] = "Play/Pause",
        [0xE2] = "Mute",
        [0xE9] = "Volume up",
        [0xEA] = "Volume down",
        [0x183] = "Media player",
        [0x18A] = "Mail",
        [0x192] = "Calculator",
        [0x194] = "My computer",
        [0x221] = "Browser search",
        [0x223] = "Browser home",
        [0x224] = "Browser back",
        [0x225] = "Browser forward",
        [0x227] = "Browser refresh",
        [0x22A] = "Browser favorites",
    };

    private static readonly Dictionary<int, string> FunctionNames = new()
    {
        [1] = "Factory reset",
        [2] = "Bluetooth 1",
        [3] = "Bluetooth 2",
        [4] = "Bluetooth 3",
        [5] = "2.4G reconnect",
        [6] = "Swap F-row",
        [7] = "Show battery",
        [8] = "Windows mode",
        [9] = "Mac mode",
        [10] = "Android mode",
        [11] = "Next lighting effect",
        [12] = "Next lighting color",
        [13] = "Lighting brighter",
        [14] = "Lighting dimmer",
        [15] = "Lighting faster",
        [16] = "Lighting slower",
        [17] = "Lighting off",
        [18] = "Alt+Tab",
        [19] = "Win+E",
        [20] = "Win+Tab",
        [21] = "Win+H",
        [22] = "Lock Win key",
        [23] = "Next side light effect",
        [24] = "Next side light color",
        [25] = "Side light brightness",
        [26] = "Side light speed",
        [27] = "Next front bar effect",
        [28] = "Front bar speed",
        [29] = "Next front bar color",
        [30] = "Ctrl+Up",
        [31] = "USB mode",
        [32] = "Lighting direction",
        [33] = "Alt+Esc",
        [34] = "Shift+GAT",
        [35] = "Screen left",
        [36] = "Screen right",
        [37] = "Screen confirm",
        [38] = "Lighting test",
        [39] = "Screen off",
        [40] = "Next dot matrix effect",
        [41] = "Dot matrix brighter",
        [42] = "Dot matrix dimmer",
        [43] = "Dot matrix slower",
        [44] = "Dot matrix faster",
        [45] = "Wake by any key on/off",
        [46] = "Knob mode",
        [47] = "Win+X",
        [48] = "Swap Ctrl and Caps",
        [49] = "Block driver settings on/off",
        [50] = "Ctrl+Down",
        [51] = "Next lighting effect",
        [52] = "Previous lighting effect",
        [53] = "Win+D",
        [54] = "Next sound light color",
        [55] = "Next sound light mode",
        [56] = "Sound light on/off",
        [57] = "Home",
        [58] = "iOS mode",
        [59] = "Dot matrix test mode",
        [60] = "Dot matrix test color",
        [61] = "Front bar brightness",
        [62] = "Dot matrix on/off",
        [63] = "GIF mode",
        [64] = "Front bar faster",
        [65] = "Front bar slower",
        [66] = "Front bar brighter",
        [67] = "Front bar dimmer",
        [68] = "Macros on/off",
        [69] = "Bluetooth 4",
        [70] = "Bluetooth 5",
        [71] = "Custom lighting 1",
        [72] = "Custom lighting 2",
        [73] = "Deep power saving on/off",
        [74] = "Side light block color",
        [75] = "Open driver",
        [76] = "Rapid trigger precision",
        [77] = "Top/bottom LEDs on/off",
        [78] = "Lighting direction",
        [79] = "Swap arrow keys",
        [80] = "Backlight brightness cycle",
        [81] = "Backlight speed cycle",
        [82] = "Switch USB mode",
        [83] = "Side light off",
        [84] = "Screen language Chinese",
        [85] = "Screen language English",
        [86] = "Ctrl+Space",
        [87] = "Side light rapid trigger depth",
        [88] = "Win+Space",
        [89] = "Logo LED on/off",
        [90] = "Next dot matrix color",
        [91] = "Light bar overlay mode",
        [92] = "Alt+Space",
        [93] = "White light",
        [94] = "Screenshot Win+Shift+S",
        [95] = "Actions per minute counter on/off",
        [96] = "Deep power saving on/off",
        [97] = "Show GIF",
        [98] = "Custom lighting 3",
        [99] = "Record custom lighting",
    };

    /// <summary>Describes an action.</summary>
    /// <param name="action">The slot.</param>
    /// <param name="hidUsageName">Name of a HID keyboard usage, or null when unknown.</param>
    /// <returns>A short description, such as "Esc", "L-Ctrl+C", "Volume up" or "Function 75: Open driver".</returns>
    public static string Describe(KeyAction action, Func<int, string?> hidUsageName) => Describe(action, hidUsageName, id => $"Macro {id}");

    /// <summary>Describes an action, naming macros with the given names.</summary>
    /// <param name="action">The slot.</param>
    /// <param name="hidUsageName">Name of a HID keyboard usage, or null when unknown.</param>
    /// <param name="macroName">Name of a macro by id.</param>
    /// <returns>A short description.</returns>
    public static string Describe(KeyAction action, Func<int, string?> hidUsageName, Func<int, string> macroName)
    {
        ArgumentNullException.ThrowIfNull(macroName);
        ArgumentNullException.ThrowIfNull(hidUsageName);
        if (action.PageType >= KeyAction.FunctionV2Flag)
        {
            return $"Function (new format) {Hex(action)}";
        }

        return action.Page switch
        {
            KeyActionPage.Default => "(default)",
            KeyActionPage.Keyboard => DescribeKeyboard(action, hidUsageName),
            KeyActionPage.ConsumerKey => ConsumerNames.TryGetValue(action.ConsumerUsage, out var media) ? media : $"Media 0x{action.ConsumerUsage:X3}",
            KeyActionPage.Mouse => MouseNames.TryGetValue((action.Param1, action.Param2), out var mouse) ? mouse : $"Mouse {Hex(action)}",
            KeyActionPage.Function => DescribeFunction(action.FunctionNumber),
            KeyActionPage.Macro => macroName(action.Param1) + (MacroRepeat)action.Param2 switch
            {
                MacroRepeat.Once => string.Empty,
                MacroRepeat.Times => $" ×{action.Param3}",
                MacroRepeat.Toggle => ", toggle",
                _ => $" (mode {action.Param2})",
            },
            { } page => $"{page} {Hex(action)}",
            null => $"Unknown {Hex(action)}",
        };
    }

    /// <summary>Name of a firmware function.</summary>
    /// <param name="number">The function number.</param>
    /// <returns>"Function N: name", or "Function N" when the name is unknown.</returns>
    public static string DescribeFunction(int number) =>
        FunctionNames.TryGetValue(number, out var name) ? $"Function {number}: {name}" : $"Function {number}";

    private static string DescribeKeyboard(KeyAction action, Func<int, string?> hidUsageName)
    {
        var parts = Enumerable.Range(0, ModifierNames.Length).Where(bit => (action.Param1 & 1 << bit) != 0).Select(bit => ModifierNames[bit]).ToList();
        if (action.Param2 != 0)
        {
            parts.Add(UsageName(action.Param2, hidUsageName));
        }

        return parts.Count == 0 ? "(none)" : string.Join("+", parts);
    }

    private static string UsageName(int usage, Func<int, string?> hidUsageName) =>
        usage is >= FirstModifierUsage and < FirstModifierUsage + 8
            ? ModifierNames[usage - FirstModifierUsage]
            : hidUsageName(usage) ?? $"HID 0x{usage:X2}";

    private static string Hex(KeyAction action) => $"{action.PageType:X2} {action.Param1:X2} {action.Param2:X2} {action.Param3:X2}";
}
