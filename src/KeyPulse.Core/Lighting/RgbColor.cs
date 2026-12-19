using System.Globalization;

namespace KeyPulse.Core.Lighting;

/// <summary>24-bit color of one LED.</summary>
/// <param name="Red">Red channel.</param>
/// <param name="Green">Green channel.</param>
/// <param name="Blue">Blue channel.</param>
public readonly record struct RgbColor(byte Red, byte Green, byte Blue)
{
    /// <summary>All channels off.</summary>
    public static RgbColor Black { get; } = new(0, 0, 0);

    /// <summary>Parses <c>RRGGBB</c>, with or without a leading <c>#</c>.</summary>
    /// <param name="text">The text to parse.</param>
    /// <param name="color">The parsed color.</param>
    /// <returns>Whether the text was a valid color.</returns>
    public static bool TryParseHex(string text, out RgbColor color)
    {
        ArgumentNullException.ThrowIfNull(text);
        color = Black;
        var hex = text.TrimStart('#');
        if (hex.Length != 6 || !int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var rgb))
        {
            return false;
        }

        color = new RgbColor((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        return true;
    }

    /// <inheritdoc />
    public override string ToString() => $"{Red:X2}{Green:X2}{Blue:X2}";
}
