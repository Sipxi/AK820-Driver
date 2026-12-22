using SkiaSharp;

namespace Ak820Driver.Imaging;

/// <summary>
/// Decodes the frames of an animation in order, each one fully composed. A GIF frame often only
/// paints what changed, on top of an earlier frame; this keeps exactly those earlier frames that a
/// later one still builds on, so long animations do not fill the memory.
/// </summary>
internal sealed class ComposedFrameDecoder : IDisposable
{
    private const int NoFrame = -1;

    private readonly SKCodec codec;
    private readonly SKImageInfo frameInfo;
    private readonly SKCodecFrameInfo[] frames;
    private readonly int[] lastFrameNeeding;
    private readonly Dictionary<int, SKBitmap> keptFrames = [];
    private SKBitmap? current;

    public ComposedFrameDecoder(SKCodec codec)
    {
        this.codec = codec;
        frameInfo = new SKImageInfo(codec.Info.Width, codec.Info.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        frames = codec.FrameInfo;
        lastFrameNeeding = FindLastFrameNeedingEach(frames);
    }

    /// <summary>Decodes the next frame. Frames must be asked for in order, starting at 0.</summary>
    /// <param name="frameIndex">The frame.</param>
    /// <returns>The composed frame; valid until the next call or until disposal.</returns>
    /// <exception cref="UnsupportedImageException">The frame could not be decoded.</exception>
    public SKBitmap Decode(int frameIndex)
    {
        var requiredFrame = frameIndex < frames.Length ? frames[frameIndex].RequiredFrame : NoFrame;
        var bitmap = StartFrom(requiredFrame, out var priorFrame);
        var result = codec.GetPixels(frameInfo, bitmap.GetPixels(), new SKCodecOptions(frameIndex, priorFrame));
        if (result is not (SKCodecResult.Success or SKCodecResult.IncompleteInput))
        {
            bitmap.Dispose();
            throw new UnsupportedImageException($"Frame {frameIndex + 1} could not be decoded ({result}).");
        }

        var previous = current;
        current = bitmap;
        if (lastFrameNeeding.Length > frameIndex && lastFrameNeeding[frameIndex] > frameIndex)
        {
            keptFrames[frameIndex] = bitmap;
        }

        ForgetFramesNoLongerNeeded(frameIndex);
        DisposeIfUnused(previous);
        return bitmap;
    }

    public void Dispose()
    {
        var owned = keptFrames.Values.Append(current).OfType<SKBitmap>().Distinct().ToArray();
        keptFrames.Clear();
        current = null;
        foreach (var bitmap in owned)
        {
            bitmap.Dispose();
        }
    }

    private static int[] FindLastFrameNeedingEach(SKCodecFrameInfo[] frames)
    {
        var lastNeeding = Enumerable.Repeat(NoFrame, frames.Length).ToArray();
        for (var index = 0; index < frames.Length; index++)
        {
            if (frames[index].RequiredFrame is var required and >= 0)
            {
                lastNeeding[required] = index;
            }
        }

        return lastNeeding;
    }

    /// <summary>
    /// A frame that builds on a kept frame starts as its copy. Otherwise it starts empty and the codec
    /// decodes any frame it needs itself.
    /// </summary>
    private SKBitmap StartFrom(int requiredFrame, out int priorFrame)
    {
        if (requiredFrame != NoFrame && keptFrames.TryGetValue(requiredFrame, out var prior))
        {
            priorFrame = requiredFrame;
            return prior.Copy();
        }

        priorFrame = NoFrame;
        var bitmap = new SKBitmap(frameInfo);
        bitmap.Erase(SKColors.Transparent);
        return bitmap;
    }

    private void ForgetFramesNoLongerNeeded(int frameIndex)
    {
        foreach (var keptIndex in keptFrames.Keys.Where(keptIndex => lastFrameNeeding[keptIndex] <= frameIndex).ToArray())
        {
            var bitmap = keptFrames[keptIndex];
            keptFrames.Remove(keptIndex);
            DisposeIfUnused(bitmap);
        }
    }

    private void DisposeIfUnused(SKBitmap? bitmap)
    {
        if (bitmap is not null && !ReferenceEquals(bitmap, current) && !keptFrames.ContainsValue(bitmap))
        {
            bitmap.Dispose();
        }
    }
}
