using System.Buffers.Binary;

namespace Ak820Driver.Audio.Capture;

/// <summary>Converts interleaved 32-bit float capture buffers to mono samples.</summary>
public static class SampleDecoder
{
    private const int BytesPerSample = sizeof(float);

    /// <summary>Downmixes interleaved little-endian float frames to mono.</summary>
    /// <param name="buffer">Interleaved frames.</param>
    /// <param name="channels">Channels per frame.</param>
    /// <returns>One sample per frame, the average of its channels.</returns>
    public static float[] DownmixToMono(ReadOnlySpan<byte> buffer, int channels)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(channels, 1);
        var frameCount = buffer.Length / (BytesPerSample * channels);
        var mono = new float[frameCount];
        for (var frame = 0; frame < frameCount; frame++)
        {
            var sum = 0f;
            for (var channel = 0; channel < channels; channel++)
            {
                sum += BinaryPrimitives.ReadSingleLittleEndian(buffer[((frame * channels + channel) * BytesPerSample)..]);
            }

            mono[frame] = sum / channels;
        }

        return mono;
    }

    /// <summary>Number of frames in a buffer of the given size.</summary>
    /// <param name="byteCount">Buffer size in bytes.</param>
    /// <param name="channels">Channels per frame.</param>
    /// <returns>Whole frames in the buffer.</returns>
    public static int FrameCount(int byteCount, int channels) => byteCount / (BytesPerSample * channels);
}
