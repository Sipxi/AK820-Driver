using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Screen;
using SkiaSharp;

namespace Ak820Driver.Imaging;

/// <summary>Draws onto a 128 × 128 screen bitmap and reads it back as screen pixels.</summary>
internal static class ScreenRasterizer
{
    private const int BytesPerPixel = 4;

    /// <summary>A new opaque black screen bitmap the caller owns.</summary>
    public static SKBitmap CreateScreenBitmap()
    {
        var bitmap = new SKBitmap(new SKImageInfo(ScreenGeometry.Width, ScreenGeometry.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
        bitmap.Erase(SKColors.Black);
        return bitmap;
    }

    /// <summary>Draws a picture cropped or fitted to the whole screen.</summary>
    public static void DrawPicture(SKCanvas canvas, SKBitmap source, ScreenFit fit)
    {
        var placement = ScreenPlacement.Compute(source.Width, source.Height, fit);
        using var image = SKImage.FromBitmap(source);
        var sampling = placement.KeepsPixelsSharp
            ? new SKSamplingOptions(SKFilterMode.Nearest)
            : new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear);
        canvas.DrawImage(image, ToRect(placement.Source), ToRect(placement.Destination), sampling);
    }

    /// <summary>
    /// Reads the pixels. The bitmap started opaque black, so every pixel has full alpha and
    /// premultiplying changed nothing.
    /// </summary>
    public static RgbColor[] ReadOpaquePixels(SKBitmap bitmap)
    {
        var bytes = bitmap.GetPixelSpan();
        var pixels = new RgbColor[ScreenGeometry.PixelCount];
        for (var pixelIndex = 0; pixelIndex < pixels.Length; pixelIndex++)
        {
            var offset = pixelIndex * BytesPerPixel;
            pixels[pixelIndex] = new RgbColor(bytes[offset], bytes[offset + 1], bytes[offset + 2]);
        }

        return pixels;
    }

    private static SKRect ToRect(PixelRectangle rectangle) =>
        SKRect.Create(rectangle.Left, rectangle.Top, rectangle.Width, rectangle.Height);
}
