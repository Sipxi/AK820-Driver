using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Protocol.Tests.Commands;

public sealed class MusicFrame24GCommandTests
{
    private const int Ak820ProLitLedCount = 81;
    private static readonly RgbColor Red = new(0xFF, 0x00, 0x00);

    [Fact]
    public void Full_board_frame_splits_into_three_chunks_like_the_driver()
    {
        var colors = Enumerable.Repeat(Red, Ak820ProLitLedCount).ToArray();

        var frames = RequestFrameEncoder.Encode(MusicFrame24GCommand.Request(colors), reportLength: 64);

        Assert.Equal(3, frames.Count);
        Assert.Equal(Convert.FromHexString("AA3C380000000000"), frames[0][..8]);
        Assert.Equal(Convert.FromHexString("AA3C383800000000"), frames[1][..8]);
        Assert.Equal(Convert.FromHexString("AA3C327000000100"), frames[2][..8]);
        Assert.Equal(Enumerable.Repeat(new byte[] { 0xF8, 0x00 }, 28).SelectMany(pair => pair), frames[0][8..]);
        Assert.All(frames[2][(8 + 50)..], value => Assert.Equal(0, value));
    }

    [Fact]
    public void Colors_keep_their_led_order()
    {
        RgbColor[] colors = [new(0xFF, 0, 0), new(0, 0xFF, 0), new(0, 0, 0xFF)];

        var frame = Assert.Single(RequestFrameEncoder.Encode(MusicFrame24GCommand.Request(colors), reportLength: 64));

        Assert.Equal(Convert.FromHexString("F80007E0001F"), frame[8..14]);
    }

    [Fact]
    public void Level_goes_into_header_byte_five()
    {
        var frame = RequestFrameEncoder.Encode(MusicFrame24GCommand.Request([Red], level: 7), reportLength: 64)[0];

        Assert.Equal(7, frame[5]);
    }
}
