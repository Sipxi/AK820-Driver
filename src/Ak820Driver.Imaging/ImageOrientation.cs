using SkiaSharp;

namespace Ak820Driver.Imaging;

/// <summary>
/// Turns photos upright. Phones store pictures sideways and note the turn in the EXIF orientation;
/// the decoder does not apply it. Mirrored orientations are rare and left as they are.
/// </summary>
internal static class ImageOrientation
{
    /// <summary>Returns an upright copy, or null when the picture is upright already.</summary>
    /// <param name="bitmap">The decoded picture.</param>
    /// <param name="origin">The orientation stored in the file.</param>
    /// <returns>A new bitmap the caller owns, or null.</returns>
    public static SKBitmap? Upright(SKBitmap bitmap, SKEncodedOrigin origin)
    {
        var degrees = origin switch
        {
            SKEncodedOrigin.BottomRight => 180,
            SKEncodedOrigin.RightTop => 90,
            SKEncodedOrigin.LeftBottom => 270,
            _ => 0,
        };
        return degrees == 0 ? null : Rotate(bitmap, degrees);
    }

    private static SKBitmap Rotate(SKBitmap bitmap, int degrees)
    {
        var swapsSides = degrees != 180;
        var width = swapsSides ? bitmap.Height : bitmap.Width;
        var height = swapsSides ? bitmap.Width : bitmap.Height;
        var rotated = new SKBitmap(bitmap.Info.WithSize(width, height));
        using var canvas = new SKCanvas(rotated);
        canvas.Translate(width / 2f, height / 2f);
        canvas.RotateDegrees(degrees);
        canvas.Translate(-bitmap.Width / 2f, -bitmap.Height / 2f);
        canvas.DrawBitmap(bitmap, 0, 0);
        return rotated;
    }
}
