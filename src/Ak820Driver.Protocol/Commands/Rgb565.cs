using Ak820Driver.Core.Lighting;

namespace Ak820Driver.Protocol.Commands;

/// <summary>RGB565 packing used by the 2.4G music stream (docs/RESEARCH_NOTES.md §7.4).</summary>
public static class Rgb565
{
    /// <summary>Bytes per packed color.</summary>
    public const int BytesPerColor = 2;

    /// <summary>Packs a color into 16 bits: 5 bits red, 6 bits green, 5 bits blue.</summary>
    /// <param name="color">The color to pack.</param>
    /// <returns>The packed value.</returns>
    public static ushort Pack(RgbColor color) =>
        (ushort)(((color.Red & 0xF8) << 8) | ((color.Green & 0xFC) << 3) | (color.Blue >> 3));

    /// <summary>
    /// Unpacks 16 bits back to 24-bit color, repeating the top bits into the bottom ones so white stays
    /// white. Shows how a color will look after packing.
    /// </summary>
    /// <param name="packed">A packed color.</param>
    /// <returns>The color.</returns>
    public static RgbColor Unpack(ushort packed)
    {
        var red = packed >> 11;
        var green = (packed >> 5) & 0x3F;
        var blue = packed & 0x1F;
        return new RgbColor((byte)(red << 3 | red >> 2), (byte)(green << 2 | green >> 4), (byte)(blue << 3 | blue >> 2));
    }

    /// <summary>Writes the packed color big-endian, as the driver sends it.</summary>
    /// <param name="color">The color to write.</param>
    /// <param name="destination">At least <see cref="BytesPerColor"/> bytes.</param>
    public static void WriteBigEndian(RgbColor color, Span<byte> destination)
    {
        var packed = Pack(color);
        destination[0] = (byte)(packed >> 8);
        destination[1] = (byte)packed;
    }
}
