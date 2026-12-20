using System.Globalization;

namespace Ak820Driver.Core.Lighting;

/// <summary>24-bit color of one LED.</summary>
/// <param name="Red">Red channel.</param>
/// <param name="Green">Green channel.</param>
/// <param name="Blue">Blue channel.</param>
public readonly record struct RgbColor(byte Red, byte Green, byte Blue)
{
    /// <summary>All channels off.</summary>
    public static RgbColor Black { get; } = new(0, 0, 0);

    /// <summary>Builds a color from hue, saturation and value.</summary>
    /// <param name="hueDegrees">Hue in degrees; any value, wrapped to 0..360.</param>
    /// <param name="saturation">Saturation, 0..1.</param>
    /// <param name="value">Brightness, 0..1.</param>
    /// <returns>The color.</returns>
    public static RgbColor FromHsv(double hueDegrees, double saturation, double value)
    {
        var hue = (hueDegrees % 360 + 360) % 360 / 60;
        var chroma = Math.Clamp(value, 0, 1) * Math.Clamp(saturation, 0, 1);
        var secondary = chroma * (1 - Math.Abs(hue % 2 - 1));
        var lightness = Math.Clamp(value, 0, 1) - chroma;
        var (red, green, blue) = (int)hue switch
        {
            0 => (chroma, secondary, 0.0),
            1 => (secondary, chroma, 0.0),
            2 => (0.0, chroma, secondary),
            3 => (0.0, secondary, chroma),
            4 => (secondary, 0.0, chroma),
            _ => (chroma, 0.0, secondary),
        };
        return new RgbColor(ToByte(red + lightness), ToByte(green + lightness), ToByte(blue + lightness));
    }

    /// <summary>The color with every channel multiplied by a factor clamped to 0..1.</summary>
    /// <param name="factor">Brightness factor.</param>
    /// <returns>The dimmed color.</returns>
    public RgbColor Scale(double factor)
    {
        var clamped = Math.Clamp(factor, 0, 1);
        return new RgbColor(ToByte(Red / 255.0 * clamped), ToByte(Green / 255.0 * clamped), ToByte(Blue / 255.0 * clamped));
    }

    /// <summary>Blends two colors.</summary>
    /// <param name="from">The color at weight 0.</param>
    /// <param name="to">The color at weight 1.</param>
    /// <param name="weight">Share of <paramref name="to"/>, clamped to 0..1.</param>
    /// <returns>The blended color.</returns>
    public static RgbColor Mix(RgbColor from, RgbColor to, double weight)
    {
        var clamped = Math.Clamp(weight, 0, 1);
        return new RgbColor(
            (byte)Math.Round(from.Red + (to.Red - from.Red) * clamped),
            (byte)Math.Round(from.Green + (to.Green - from.Green) * clamped),
            (byte)Math.Round(from.Blue + (to.Blue - from.Blue) * clamped));
    }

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

    private static byte ToByte(double unit) => (byte)Math.Round(Math.Clamp(unit, 0, 1) * 255);

    /// <inheritdoc />
    public override string ToString() => $"{Red:X2}{Green:X2}{Blue:X2}";
}
