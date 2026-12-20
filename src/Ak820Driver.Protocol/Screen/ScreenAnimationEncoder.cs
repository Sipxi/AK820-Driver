using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Protocol.Screen;

/// <summary>
/// Builds the content of a screen upload the way the official driver's <c>saveGif</c> does: a 256-byte
/// header (frame count, one delay byte between each pair of frames, a zero, then 0xFF), followed by every
/// frame as RGB565 (RESEARCH_NOTES §10, driver functions <c>AT</c> and <c>Se</c>).
/// </summary>
public static class ScreenAnimationEncoder
{
    /// <summary>Length of the frame table in front of the pixels.</summary>
    public const int HeaderLength = 256;

    /// <summary>Bytes per frame.</summary>
    public const int FrameLength = ScreenGeometry.PixelCount * Rgb565.BytesPerColor;

    /// <summary>One delay unit. The driver multiplies GIF delays in hundredths of a second by 5.</summary>
    public static readonly TimeSpan DelayUnit = TimeSpan.FromMilliseconds(2);

    private const byte HeaderPadding = 0xFF;

    /// <summary>Encodes the frames.</summary>
    /// <param name="frames">One to <see cref="HeaderLength"/> − 2 frames.</param>
    /// <param name="byteOrder">Pixel byte order the keyboard reports in its device info.</param>
    /// <returns>The upload content.</returns>
    public static byte[] Encode(IReadOnlyList<ScreenFrame> frames, ScreenByteOrder byteOrder)
    {
        ArgumentNullException.ThrowIfNull(frames);
        ArgumentOutOfRangeException.ThrowIfZero(frames.Count, nameof(frames));
        ArgumentOutOfRangeException.ThrowIfGreaterThan(frames.Count, HeaderLength - 2, nameof(frames));

        var content = new byte[HeaderLength + frames.Count * FrameLength];
        WriteHeader(frames, content.AsSpan(0, HeaderLength));
        for (var frameIndex = 0; frameIndex < frames.Count; frameIndex++)
        {
            WritePixels(frames[frameIndex], byteOrder, content.AsSpan(HeaderLength + frameIndex * FrameLength, FrameLength));
        }

        return content;
    }

    /// <summary>The delay byte for a frame: whole delay units, at least 1, at most 255.</summary>
    /// <param name="delay">The wanted delay.</param>
    /// <returns>The encoded delay.</returns>
    public static byte EncodeDelay(TimeSpan delay) =>
        (byte)Math.Clamp((int)Math.Round(delay / DelayUnit), 1, byte.MaxValue);

    private static void WriteHeader(IReadOnlyList<ScreenFrame> frames, Span<byte> header)
    {
        header.Fill(HeaderPadding);
        header[0] = (byte)frames.Count;
        for (var frameIndex = 0; frameIndex < frames.Count - 1; frameIndex++)
        {
            header[frameIndex + 1] = EncodeDelay(frames[frameIndex].Delay);
        }

        header[frames.Count] = 0;
    }

    private static void WritePixels(ScreenFrame frame, ScreenByteOrder byteOrder, Span<byte> destination)
    {
        if (frame.Pixels.Count != ScreenGeometry.PixelCount)
        {
            throw new ArgumentException($"A frame needs {ScreenGeometry.PixelCount} pixels, got {frame.Pixels.Count}.", nameof(frame));
        }

        for (var pixelIndex = 0; pixelIndex < frame.Pixels.Count; pixelIndex++)
        {
            var packed = Rgb565.Pack(frame.Pixels[pixelIndex]);
            var high = (byte)(packed >> 8);
            var low = (byte)packed;
            var offset = pixelIndex * Rgb565.BytesPerColor;
            destination[offset] = byteOrder == ScreenByteOrder.HighByteFirst ? high : low;
            destination[offset + 1] = byteOrder == ScreenByteOrder.HighByteFirst ? low : high;
        }
    }
}
