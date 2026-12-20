using Ak820Driver.Core.Lighting;

namespace Ak820Driver.Protocol.Screen;

/// <summary>
/// A still image that shows colors and orientation at a glance: red top left, green top right,
/// blue bottom left, white bottom right, and a black arrow pointing up in the middle.
/// </summary>
public static class ScreenTestPattern
{
    private static readonly RgbColor Red = new(255, 0, 0);
    private static readonly RgbColor Green = new(0, 255, 0);
    private static readonly RgbColor Blue = new(0, 0, 255);
    private static readonly RgbColor White = new(255, 255, 255);
    private static readonly RgbColor Black = new(0, 0, 0);

    /// <summary>Draws the pattern.</summary>
    /// <returns>One frame.</returns>
    public static ScreenFrame Create()
    {
        var pixels = new RgbColor[ScreenGeometry.PixelCount];
        for (var y = 0; y < ScreenGeometry.Height; y++)
        {
            for (var x = 0; x < ScreenGeometry.Width; x++)
            {
                pixels[y * ScreenGeometry.Width + x] = IsArrow(x, y) ? Black : QuadrantColor(x, y);
            }
        }

        return new ScreenFrame(pixels, TimeSpan.Zero);
    }

    private static RgbColor QuadrantColor(int x, int y)
    {
        var isLeft = x < ScreenGeometry.Width / 2;
        var isTop = y < ScreenGeometry.Height / 2;
        return (isTop, isLeft) switch
        {
            (true, true) => Red,
            (true, false) => Green,
            (false, true) => Blue,
            _ => White,
        };
    }

    private static bool IsArrow(int x, int y)
    {
        const int Center = ScreenGeometry.Width / 2;
        const int HeadTop = 24;
        const int HeadBottom = 64;
        const int StemBottom = 104;
        const int StemHalfWidth = 8;
        if (y >= HeadTop && y < HeadBottom)
        {
            return Math.Abs(x - Center) <= y - HeadTop;
        }

        return y >= HeadBottom && y < StemBottom && Math.Abs(x - Center) <= StemHalfWidth;
    }
}
