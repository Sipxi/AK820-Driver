using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Screen;
using SkiaSharp;

namespace Ak820Driver.Imaging;

/// <summary>
/// Reads a PNG, JPEG, BMP, WebP or GIF file and turns it into screen frames: upright, cropped or fitted
/// to 128 × 128, and animations fitted into the keyboard's frame limit.
/// </summary>
public static class ScreenImageLoader
{
    /// <summary>Pictures above this size are refused, so a stray huge file cannot eat the memory.</summary>
    public const long MaxSourcePixels = 64_000_000;

    /// <summary>Loads a file.</summary>
    /// <param name="path">The picture file.</param>
    /// <param name="fit">Crop or fit.</param>
    /// <param name="maxFrames">How many frames the keyboard takes.</param>
    /// <param name="cancellationToken">Cancels between frames.</param>
    /// <returns>The prepared picture.</returns>
    /// <exception cref="UnsupportedImageException">The file is not a readable picture.</exception>
    public static PreparedScreenImage Load(string path, ScreenFit fit, int maxFrames, CancellationToken cancellationToken)
    {
        using var stream = File.OpenRead(path);
        return Load(stream, fit, maxFrames, cancellationToken);
    }

    /// <summary>Loads a picture from a stream.</summary>
    /// <param name="stream">The encoded picture.</param>
    /// <param name="fit">Crop or fit.</param>
    /// <param name="maxFrames">How many frames the keyboard takes.</param>
    /// <param name="cancellationToken">Cancels between frames.</param>
    /// <returns>The prepared picture.</returns>
    /// <exception cref="UnsupportedImageException">The stream is not a readable picture.</exception>
    public static PreparedScreenImage Load(Stream stream, ScreenFit fit, int maxFrames, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var codec = SKCodec.Create(stream) ?? throw new UnsupportedImageException("This file is not a picture the app can read.");
        if ((long)codec.Info.Width * codec.Info.Height > MaxSourcePixels)
        {
            throw new UnsupportedImageException($"The picture is too big ({codec.Info.Width} × {codec.Info.Height}).");
        }

        var sourceDelays = ReadSourceDelays(codec);
        var timeline = ScreenTimeline.Plan(sourceDelays, maxFrames);
        var renderedFrames = RenderNeededFrames(codec, timeline, fit, cancellationToken, out var uprightSize);
        var frames = timeline.Select(frame => new ScreenFrame(renderedFrames[frame.SourceIndex], frame.Delay)).ToArray();
        return new PreparedScreenImage(frames, sourceDelays.Length, uprightSize.Width, uprightSize.Height);
    }

    private static TimeSpan[] ReadSourceDelays(SKCodec codec)
    {
        var frames = codec.FrameInfo;
        return frames.Length > 1 ? frames.Select(frame => TimeSpan.FromMilliseconds(frame.Duration)).ToArray() : [TimeSpan.Zero];
    }

    private static Dictionary<int, RgbColor[]> RenderNeededFrames(
        SKCodec codec, IReadOnlyList<TimelineFrame> timeline, ScreenFit fit, CancellationToken cancellationToken, out SKSizeI uprightSize)
    {
        var neededFrames = timeline.Select(frame => frame.SourceIndex).ToHashSet();
        var rendered = new Dictionary<int, RgbColor[]>(neededFrames.Count);
        uprightSize = new SKSizeI(codec.Info.Width, codec.Info.Height);
        using var decoder = new ComposedFrameDecoder(codec);
        for (var frameIndex = 0; frameIndex <= neededFrames.Max(); frameIndex++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var composed = decoder.Decode(frameIndex);
            if (!neededFrames.Contains(frameIndex))
            {
                continue;
            }

            using var upright = ImageOrientation.Upright(composed, codec.EncodedOrigin);
            var source = upright ?? composed;
            uprightSize = new SKSizeI(source.Width, source.Height);
            rendered[frameIndex] = RenderToScreen(source, fit);
        }

        return rendered;
    }

    private static RgbColor[] RenderToScreen(SKBitmap source, ScreenFit fit)
    {
        using var target = ScreenRasterizer.CreateScreenBitmap();
        using (var canvas = new SKCanvas(target))
        {
            ScreenRasterizer.DrawPicture(canvas, source, fit);
        }

        return ScreenRasterizer.ReadOpaquePixels(target);
    }
}
