using Ak820Driver.Audio.Capture;

namespace Ak820Driver.Audio.Tests.Capture;

public sealed class SampleDecoderTests
{
    [Fact]
    public void Stereo_frames_are_averaged_to_mono()
    {
        float[] interleaved = [1f, 0f, 0.5f, -0.5f, -1f, -1f];
        var bytes = new byte[interleaved.Length * sizeof(float)];
        Buffer.BlockCopy(interleaved, 0, bytes, 0, bytes.Length);

        var mono = SampleDecoder.DownmixToMono(bytes, channels: 2);

        Assert.Equal([0.5f, 0f, -1f], mono);
    }

    [Fact]
    public void Frame_count_ignores_a_partial_frame()
    {
        Assert.Equal(2, SampleDecoder.FrameCount(byteCount: 20, channels: 2));
    }
}
