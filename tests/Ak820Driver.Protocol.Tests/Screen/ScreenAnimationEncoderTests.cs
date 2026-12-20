using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Screen;

namespace Ak820Driver.Protocol.Tests.Screen;

public sealed class ScreenAnimationEncoderTests
{
    [Fact]
    public void Still_image_has_a_one_frame_header_and_low_byte_first_pixels()
    {
        var frame = Filled(new RgbColor(255, 0, 0));

        var content = ScreenAnimationEncoder.Encode([frame], ScreenByteOrder.LowByteFirst);

        Assert.Equal(256 + 32768, content.Length);
        Assert.Equal(new byte[] { 1, 0, 0xFF, 0xFF }, content[..4]);
        Assert.All(content[2..256], value => Assert.Equal(0xFF, value));
        Assert.Equal(new byte[] { 0x00, 0xF8 }, content[256..258]);
    }

    [Fact]
    public void High_byte_first_order_swaps_the_pixel_bytes()
    {
        var content = ScreenAnimationEncoder.Encode([Filled(new RgbColor(255, 0, 0))], ScreenByteOrder.HighByteFirst);

        Assert.Equal(new byte[] { 0xF8, 0x00 }, content[256..258]);
    }

    [Fact]
    public void Animation_header_lists_the_delays_between_frames_in_two_millisecond_units()
    {
        var black = new RgbColor(0, 0, 0);
        ScreenFrame[] frames =
        [
            Filled(black) with { Delay = TimeSpan.FromMilliseconds(100) },
            Filled(black) with { Delay = TimeSpan.FromMilliseconds(40) },
            Filled(black) with { Delay = TimeSpan.FromSeconds(5) },
        ];

        var content = ScreenAnimationEncoder.Encode(frames, ScreenByteOrder.LowByteFirst);

        Assert.Equal(new byte[] { 3, 50, 20, 0, 0xFF }, content[..5]);
        Assert.Equal(256 + 3 * 32768, content.Length);
    }

    [Fact]
    public void Delays_are_clamped_to_one_byte()
    {
        Assert.Equal(1, ScreenAnimationEncoder.EncodeDelay(TimeSpan.Zero));
        Assert.Equal(255, ScreenAnimationEncoder.EncodeDelay(TimeSpan.FromSeconds(2)));
    }

    [Fact]
    public void A_frame_of_the_wrong_size_is_refused()
    {
        var frame = new ScreenFrame(new RgbColor[10], TimeSpan.Zero);

        Assert.Throws<ArgumentException>(() => ScreenAnimationEncoder.Encode([frame], ScreenByteOrder.LowByteFirst));
    }

    private static ScreenFrame Filled(RgbColor color) =>
        new(Enumerable.Repeat(color, ScreenGeometry.PixelCount).ToArray(), TimeSpan.Zero);
}
