namespace Ak820Driver.Effects.Live;

/// <summary>Names of the key rows used as bars.</summary>
internal static class KeyRows
{
    public static IReadOnlyList<string> Function { get; } = [.. Enumerable.Range(1, 12).Select(number => $"F{number}")];

    public static IReadOnlyList<string> Digits { get; } = ["1 !", "2 @", "3 #", "4 $", "5 %", "6 ^", "7 &", "8 *", "9 (", "0 )"];

    public static IReadOnlyList<string> TopLetters { get; } = ["Q", "W", "E", "R", "T", "Y", "U", "I", "O", "P"];
}
