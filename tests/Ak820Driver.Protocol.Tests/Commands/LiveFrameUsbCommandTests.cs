using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Protocol.Tests.Commands;

public sealed class LiveFrameUsbCommandTests
{
    private static readonly RgbColor Red = new(0xFF, 0x00, 0x00);

    [Fact]
    public void Full_board_frame_splits_into_six_chunks_like_the_driver()
    {
        var ledIndices = KnownLayouts.Ak820ProAnsi.Keys.Select(key => key.LedIndex).ToArray();
        var colors = Enumerable.Repeat(Red, ledIndices.Length).ToArray();

        var frames = RequestFrameEncoder.Encode(LiveFrameUsbCommand.Request(ledIndices, colors), reportLength: 64);

        Assert.Equal(6, frames.Count);
        Assert.Equal(Convert.FromHexString("AA32380000000000"), frames[0][..8]);
        Assert.Equal(Convert.FromHexString("AA32383800000000"), frames[1][..8]);
        Assert.Equal(Convert.FromHexString("AA322C1801000100"), frames[5][..8]);
        Assert.Equal(Convert.FromHexString("00FF000001FF0000"), frames[0][8..16]);
        Assert.All(frames[5][(8 + 44)..], value => Assert.Equal(0, value));
    }

    [Fact]
    public void Each_key_carries_its_led_index_before_its_color()
    {
        var frame = Assert.Single(RequestFrameEncoder.Encode(
            LiveFrameUsbCommand.Request([106, 16], [new RgbColor(1, 2, 3), new RgbColor(4, 5, 6)], level: 7), reportLength: 64));

        Assert.Equal(Convert.FromHexString("AA32080000070100"), frame[..8]);
        Assert.Equal(Convert.FromHexString("6A01020310040506"), frame[8..16]);
    }

    [Fact]
    public void A_color_count_that_does_not_match_the_keys_is_refused()
    {
        Assert.Throws<ArgumentException>(() => LiveFrameUsbCommand.Request([0, 1], [Red]));
    }
}
