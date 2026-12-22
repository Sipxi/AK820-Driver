using Ak820Driver.Protocol.Screen;
using SkiaSharp;

namespace Ak820Driver.Imaging;

/// <summary>
/// Draws the Now Playing picture: the cover over the whole screen, darkened towards the bottom, with the
/// title and artist on top. Without a cover a warm gradient with a note takes its place.
/// </summary>
public static class NowPlayingScreen
{
    private const float SideMargin = 6;
    private const float TitleSize = 14;
    private const float ArtistSize = 11;
    private const float TitleBaseline = 106;
    private const float ArtistBaseline = 121;
    private const float ShadeTop = 52;
    private const string Ellipsis = "…";
    private const string Note = "♪";
    private const string FontFamily = "Segoe UI";

    private static readonly SKColor ShadeColor = new(0, 0, 0, 220);
    private static readonly SKColor TitleColor = new(0xFF, 0xF8, 0xF0);
    private static readonly SKColor ArtistColor = new(0xD9, 0xC9, 0xBA);
    private static readonly SKColor GradientTop = new(0x5A, 0x3C, 0x2C);
    private static readonly SKColor GradientBottom = new(0x1E, 0x17, 0x13);
    private static readonly SKColor NoteColor = new(0xD9, 0x97, 0x6F);

    /// <summary>Draws the picture.</summary>
    /// <param name="title">Track title.</param>
    /// <param name="artist">Artist; may be empty.</param>
    /// <param name="cover">The encoded cover picture, or null. A cover that cannot be read is left out.</param>
    /// <returns>One still frame.</returns>
    public static ScreenFrame Render(string title, string artist, Stream? cover)
    {
        ArgumentNullException.ThrowIfNull(title);
        ArgumentNullException.ThrowIfNull(artist);
        using var target = ScreenRasterizer.CreateScreenBitmap();
        using (var canvas = new SKCanvas(target))
        {
            using var coverBitmap = cover is null ? null : SKBitmap.Decode(cover);
            if (coverBitmap is not null)
            {
                ScreenRasterizer.DrawPicture(canvas, coverBitmap, ScreenFit.Crop);
            }
            else
            {
                DrawPlaceholder(canvas);
            }

            DrawShade(canvas);
            DrawLine(canvas, title, TitleSize, SKFontStyle.Bold, TitleColor, TitleBaseline);
            DrawLine(canvas, artist, ArtistSize, SKFontStyle.Normal, ArtistColor, ArtistBaseline);
        }

        return new ScreenFrame(ScreenRasterizer.ReadOpaquePixels(target), TimeSpan.Zero);
    }

    /// <summary>Cuts text to the given width, ending it with an ellipsis when it had to be cut.</summary>
    /// <param name="text">The text.</param>
    /// <param name="maxWidth">The width in pixels.</param>
    /// <param name="measure">Measures the width of a piece of text.</param>
    /// <returns>The text that fits.</returns>
    public static string FitToWidth(string text, float maxWidth, Func<string, float> measure)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(measure);
        if (measure(text) <= maxWidth)
        {
            return text;
        }

        var length = text.Length;
        while (length > 0 && measure(text[..length].TrimEnd() + Ellipsis) > maxWidth)
        {
            length--;
        }

        return length == 0 ? string.Empty : text[..length].TrimEnd() + Ellipsis;
    }

    private static void DrawPlaceholder(SKCanvas canvas)
    {
        using var gradient = SKShader.CreateLinearGradient(
            new SKPoint(0, 0), new SKPoint(0, ScreenGeometry.Height), [GradientTop, GradientBottom], SKShaderTileMode.Clamp);
        using var paint = new SKPaint { Shader = gradient };
        canvas.DrawRect(0, 0, ScreenGeometry.Width, ScreenGeometry.Height, paint);

        using var noteFont = new SKFont(TypefaceFor(Note, SKFontStyle.Normal), 48) { Edging = SKFontEdging.Antialias };
        using var notePaint = new SKPaint { Color = NoteColor, IsAntialias = true };
        canvas.DrawText(Note, ScreenGeometry.Width / 2f, 64, SKTextAlign.Center, noteFont, notePaint);
    }

    private static void DrawShade(SKCanvas canvas)
    {
        using var shade = SKShader.CreateLinearGradient(
            new SKPoint(0, ShadeTop), new SKPoint(0, ScreenGeometry.Height), [SKColors.Transparent, ShadeColor], SKShaderTileMode.Clamp);
        using var paint = new SKPaint { Shader = shade };
        canvas.DrawRect(0, ShadeTop, ScreenGeometry.Width, ScreenGeometry.Height - ShadeTop, paint);
    }

    private static void DrawLine(SKCanvas canvas, string text, float size, SKFontStyle style, SKColor color, float baseline)
    {
        if (text.Length == 0)
        {
            return;
        }

        using var font = new SKFont(TypefaceFor(text, style), size) { Edging = SKFontEdging.Antialias, Subpixel = true };
        using var paint = new SKPaint { Color = color, IsAntialias = true };
        var fitted = FitToWidth(text, ScreenGeometry.Width - 2 * SideMargin, piece => font.MeasureText(piece));
        canvas.DrawText(fitted, SideMargin, baseline, SKTextAlign.Left, font, paint);
    }

    /// <summary>Segoe UI covers Latin and Cyrillic; for other scripts (CJK, for one) Windows picks a font that has the glyphs.</summary>
    private static SKTypeface TypefaceFor(string text, SKFontStyle style)
    {
        var typeface = SKTypeface.FromFamilyName(FontFamily, style);
        if (typeface.ContainsGlyphs(text))
        {
            return typeface;
        }

        var missing = text.EnumerateRunes().FirstOrDefault(rune => !typeface.ContainsGlyph(rune.Value));
        return SKFontManager.Default.MatchCharacter(FontFamily, style, null, missing.Value) ?? typeface;
    }
}
