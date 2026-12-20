using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Screen;

namespace Ak820Driver.Protocol.Tests.Screen;

public sealed class ScreenTestAnimationTests
{
    [Fact]
    public void Eight_frames_with_500_ms_encode_delay_byte_250_and_take_sixty_five_reports()
    {
        var frames = ScreenTestAnimation.Create(TimeSpan.FromMilliseconds(500));

        var content = ScreenAnimationEncoder.Encode(frames, ScreenByteOrder.LowByteFirst);

        Assert.Equal(8, frames.Count);
        Assert.Equal(Convert.FromHexString("08FAFAFAFAFAFAFA00FF"), content[..10]);
        Assert.Equal(65, ScreenUploadFrames.Encode(content).Count);
    }

    [Fact]
    public void Each_frame_has_its_own_background_and_a_black_digit_in_the_middle()
    {
        var frames = ScreenTestAnimation.Create(TimeSpan.FromMilliseconds(500));

        Assert.Equal(8, frames.Select(frame => frame.Pixels[0]).Distinct().Count());
        Assert.Equal(new RgbColor(0, 0, 0), frames[7].Pixels[64 * 128 + 64]);
        Assert.Equal(new RgbColor(255, 255, 255), frames[7].Pixels[0]);
    }
}
