namespace Ak820Driver.Protocol.Keys;

/// <summary>An action the app offers, with its name.</summary>
/// <param name="Title">Name shown to the user.</param>
/// <param name="Action">The slot value.</param>
public sealed record KeyActionChoice(string Title, KeyAction Action);

/// <summary>
/// What the app lets a key do besides sending another key. The firmware functions are a vetted subset:
/// never factory reset, nothing that switches the connection (a key that suddenly moves the keyboard to
/// Bluetooth looks like a broken keyboard), nothing that blocks the driver, and nothing for hardware the
/// AK820 Pro does not have (side light, front bar, dot matrix, sound light).
/// </summary>
public static class KeyActionCatalog
{
    private const byte MouseButton = 1;
    private const byte MouseWheel = 3;
    private const int MacroSlotCount = 100;

    /// <summary>Media and application keys.</summary>
    public static IReadOnlyList<KeyActionChoice> Media { get; } =
    [
        Consumer("Play/Pause", 0xCD),
        Consumer("Next track", 0xB5),
        Consumer("Previous track", 0xB6),
        Consumer("Stop", 0xB7),
        Consumer("Volume up", 0xE9),
        Consumer("Volume down", 0xEA),
        Consumer("Mute", 0xE2),
        Consumer("Calculator", 0x192),
        Consumer("My computer", 0x194),
        Consumer("Mail", 0x18A),
        Consumer("Media player", 0x183),
        Consumer("Browser home", 0x223),
        Consumer("Browser back", 0x224),
        Consumer("Browser forward", 0x225),
        Consumer("Browser refresh", 0x227),
        Consumer("Browser search", 0x221),
        Consumer("Browser favorites", 0x22A),
    ];

    /// <summary>Mouse buttons and the wheel.</summary>
    public static IReadOnlyList<KeyActionChoice> Mouse { get; } =
    [
        new("Mouse left", new KeyAction((byte)KeyActionPage.Mouse, MouseButton, 1, 0)),
        new("Mouse right", new KeyAction((byte)KeyActionPage.Mouse, MouseButton, 2, 0)),
        new("Mouse middle", new KeyAction((byte)KeyActionPage.Mouse, MouseButton, 4, 0)),
        new("Mouse back", new KeyAction((byte)KeyActionPage.Mouse, MouseButton, 8, 0)),
        new("Mouse forward", new KeyAction((byte)KeyActionPage.Mouse, MouseButton, 16, 0)),
        new("Wheel up", new KeyAction((byte)KeyActionPage.Mouse, MouseWheel, 1, 0)),
        new("Wheel down", new KeyAction((byte)KeyActionPage.Mouse, MouseWheel, 255, 0)),
    ];

    /// <summary>Firmware functions that are safe to put on a key.</summary>
    public static IReadOnlyList<KeyActionChoice> Functions { get; } =
        new[]
        {
            11, 52, 12, 13, 14, 15, 16, 17, 32, 80, 81, 93,
            35, 36, 37, 39, 97, 84, 85,
            18, 33, 19, 20, 21, 47, 53, 86, 88, 92, 94, 30, 50,
            22, 6, 7, 46, 75,
        }
        .Select(number => new KeyActionChoice(KeyActionNames.DescribeFunction(number), Function(number)))
        .ToArray();

    /// <summary>Whether an action is one the app may write: a key, a mouse or media action, a vetted function, or the default.</summary>
    /// <param name="action">The action.</param>
    /// <returns>True when the app may put it on a key.</returns>
    public static bool IsOffered(KeyAction action) => action.Page switch
    {
        KeyActionPage.Default => action == default,
        KeyActionPage.Keyboard => action.Param3 == 0,
        KeyActionPage.ConsumerKey or KeyActionPage.Mouse => Media.Concat(Mouse).Any(choice => choice.Action == action),
        KeyActionPage.Function => Functions.Any(choice => choice.Action == action),
        KeyActionPage.Macro => action.Param1 < MacroSlotCount && Enum.IsDefined((MacroRepeat)action.Param2) && (action.Param2 == (byte)MacroRepeat.Times || action.Param3 == 0),
        _ => false,
    };

    /// <summary>A key that runs a macro.</summary>
    /// <param name="macroId">Macro slot 0–99.</param>
    /// <param name="repeat">How the macro repeats.</param>
    /// <param name="count">How many times, for <see cref="MacroRepeat.Times"/>; 1–255.</param>
    /// <returns>The action.</returns>
    public static KeyAction Macro(int macroId, MacroRepeat repeat, int count = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(macroId);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(macroId, MacroSlotCount);
        var times = repeat == MacroRepeat.Times ? Math.Clamp(count, 1, byte.MaxValue) : 0;
        return new KeyAction((byte)KeyActionPage.Macro, (byte)macroId, (byte)repeat, (byte)times);
    }

    private static KeyActionChoice Consumer(string title, int usage) =>
        new(title, new KeyAction((byte)KeyActionPage.ConsumerKey, (byte)usage, (byte)(usage >> 8), 0));

    private static KeyAction Function(int number) =>
        new((byte)KeyActionPage.Function, (byte)(number >> 16), (byte)(number >> 8), (byte)number);
}
