using Ak820Driver.Protocol.Screen;

namespace Ak820Driver.Imaging;

/// <summary>A rectangle in pixels.</summary>
/// <param name="Left">Left edge.</param>
/// <param name="Top">Top edge.</param>
/// <param name="Width">Width.</param>
/// <param name="Height">Height.</param>
public readonly record struct PixelRectangle(float Left, float Top, float Width, float Height);

/// <summary>Which part of a picture is drawn, and where on the screen it lands.</summary>
/// <param name="Source">The part of the picture that is used.</param>
/// <param name="Destination">Where it goes on the 128 × 128 screen.</param>
public sealed record ScreenPlacement(PixelRectangle Source, PixelRectangle Destination)
{
    private const float NearestNeighborScale = 2;

    /// <summary>
    /// True when the picture is blown up at least twice. Small pixel art stays sharp that way;
    /// smoothing would blur it.
    /// </summary>
    public bool KeepsPixelsSharp => Destination.Width / Source.Width >= NearestNeighborScale;

    /// <summary>Places a picture of the given size.</summary>
    /// <param name="sourceWidth">Picture width in pixels.</param>
    /// <param name="sourceHeight">Picture height in pixels.</param>
    /// <param name="fit">Crop or fit.</param>
    /// <returns>The placement.</returns>
    public static ScreenPlacement Compute(int sourceWidth, int sourceHeight, ScreenFit fit)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sourceHeight);
        return fit == ScreenFit.Crop ? Crop(sourceWidth, sourceHeight) : Fit(sourceWidth, sourceHeight);
    }

    private static ScreenPlacement Crop(int sourceWidth, int sourceHeight)
    {
        float side = Math.Min(sourceWidth, sourceHeight);
        var source = new PixelRectangle((sourceWidth - side) / 2, (sourceHeight - side) / 2, side, side);
        return new ScreenPlacement(source, FullScreen);
    }

    private static ScreenPlacement Fit(int sourceWidth, int sourceHeight)
    {
        var scale = Math.Min((float)ScreenGeometry.Width / sourceWidth, (float)ScreenGeometry.Height / sourceHeight);
        var width = sourceWidth * scale;
        var height = sourceHeight * scale;
        var destination = new PixelRectangle((ScreenGeometry.Width - width) / 2, (ScreenGeometry.Height - height) / 2, width, height);
        return new ScreenPlacement(new PixelRectangle(0, 0, sourceWidth, sourceHeight), destination);
    }

    private static PixelRectangle FullScreen => new(0, 0, ScreenGeometry.Width, ScreenGeometry.Height);
}
