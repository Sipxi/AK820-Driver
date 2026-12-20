using Ak820Driver.Core.Lighting;

namespace Ak820Driver.Protocol.Screen;

/// <summary>
/// Eight frames, each a different color with a large digit from 1 to 8, all with the same delay.
/// Timing the run from 1 to 8 shows whether the keyboard reads frame delays in the expected unit.
/// </summary>
public static class ScreenTestAnimation
{
    /// <summary>Number of frames.</summary>
    public const int FrameCount = 8;

    private const int GlyphColumns = 3;
    private const int GlyphRows = 5;
    private const int GlyphScale = 16;

    private static readonly RgbColor Black = new(0, 0, 0);

    private static readonly RgbColor[] Backgrounds =
    [
        new(255, 0, 0), new(255, 128, 0), new(255, 255, 0), new(0, 255, 0),
        new(0, 255, 255), new(0, 64, 255), new(160, 0, 255), new(255, 255, 255),
    ];

    private static readonly string[][] Glyphs =
    [
        [".#.", "##.", ".#.", ".#.", "###"],
        ["##.", "..#", ".#.", "#..", "###"],
        ["##.", "..#", ".#.", "..#", "##."],
        ["#.#", "#.#", "###", "..#", "..#"],
        ["###", "#..", "##.", "..#", "##."],
        [".##", "#..", "###", "#.#", "###"],
        ["###", "..#", ".#.", ".#.", ".#."],
        ["###", "#.#", "###", "#.#", "###"],
    ];

    /// <summary>Draws the frames.</summary>
    /// <param name="frameDelay">How long each frame stays on screen.</param>
    /// <returns>Frames showing 1 to 8.</returns>
    public static IReadOnlyList<ScreenFrame> Create(TimeSpan frameDelay) =>
        Enumerable.Range(0, FrameCount).Select(frameIndex => DrawFrame(frameIndex, frameDelay)).ToArray();

    private static ScreenFrame DrawFrame(int frameIndex, TimeSpan frameDelay)
    {
        var pixels = new RgbColor[ScreenGeometry.PixelCount];
        Array.Fill(pixels, Backgrounds[frameIndex]);
        DrawGlyph(Glyphs[frameIndex], pixels);
        return new ScreenFrame(pixels, frameDelay);
    }

    private static void DrawGlyph(string[] glyph, RgbColor[] pixels)
    {
        const int Left = (ScreenGeometry.Width - GlyphColumns * GlyphScale) / 2;
        const int Top = (ScreenGeometry.Height - GlyphRows * GlyphScale) / 2;
        for (var y = 0; y < GlyphRows * GlyphScale; y++)
        {
            for (var x = 0; x < GlyphColumns * GlyphScale; x++)
            {
                if (glyph[y / GlyphScale][x / GlyphScale] == '#')
                {
                    pixels[(Top + y) * ScreenGeometry.Width + Left + x] = Black;
                }
            }
        }
    }
}
