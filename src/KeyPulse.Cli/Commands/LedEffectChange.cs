using System.Globalization;
using KeyPulse.Protocol.Commands;

namespace KeyPulse.Cli.Commands;

/// <summary>The settings <c>keypulse effect set</c> changes; anything left null keeps its current value.</summary>
internal sealed record LedEffectChange(byte? Red, byte? Green, byte? Blue, byte? Brightness, byte? Speed)
{
    /// <summary>Brightness and speed range reported for this board (driver config, verified on the wire).</summary>
    public const int MinLevel = 1;

    /// <summary>Upper end of the brightness and speed range.</summary>
    public const int MaxLevel = 6;

    public bool IsEmpty => this == new LedEffectChange(null, null, null, null, null);

    public LedEffect ApplyTo(LedEffect current) => current with
    {
        Red = Red ?? current.Red,
        Green = Green ?? current.Green,
        Blue = Blue ?? current.Blue,
        Brightness = Brightness ?? current.Brightness,
        Speed = Speed ?? current.Speed,
    };

    public static bool TryParse(IReadOnlyDictionary<string, string> values, TextWriter output, out LedEffectChange change)
    {
        change = new LedEffectChange(null, null, null, null, null);
        if (values.TryGetValue("--color", out var colorText))
        {
            if (!TryParseColor(colorText, out var red, out var green, out var blue))
            {
                output.WriteLine($"--color expects RRGGBB, got '{colorText}'.");
                return false;
            }

            change = change with { Red = red, Green = green, Blue = blue };
        }

        if (!TryParseLevel(values, "--brightness", output, out var brightness) || !TryParseLevel(values, "--speed", output, out var speed))
        {
            return false;
        }

        change = change with { Brightness = brightness, Speed = speed };
        return true;
    }

    private static bool TryParseColor(string text, out byte red, out byte green, out byte blue)
    {
        red = green = blue = 0;
        var hex = text.TrimStart('#');
        if (hex.Length != 6 || !int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb))
        {
            return false;
        }

        (red, green, blue) = ((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        return true;
    }

    private static bool TryParseLevel(IReadOnlyDictionary<string, string> values, string option, TextWriter output, out byte? level)
    {
        level = null;
        if (!values.TryGetValue(option, out var text))
        {
            return true;
        }

        if (!byte.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) || parsed is < MinLevel or > MaxLevel)
        {
            output.WriteLine($"{option} expects {MinLevel}-{MaxLevel}, got '{text}'.");
            return false;
        }

        level = parsed;
        return true;
    }
}
