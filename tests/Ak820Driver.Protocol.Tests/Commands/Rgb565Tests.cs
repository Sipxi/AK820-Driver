using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Protocol.Tests.Commands;

public sealed class Rgb565Tests
{
    [Theory]
    [InlineData(0xFF, 0x00, 0x00, 0xF800)]
    [InlineData(0x00, 0xFF, 0x00, 0x07E0)]
    [InlineData(0x00, 0x00, 0xFF, 0x001F)]
    [InlineData(0xFF, 0x4D, 0x00, 0xFA60)]
    [InlineData(0x07, 0x03, 0x07, 0x0000)]
    public void Pack_keeps_the_top_bits_of_each_channel(byte red, byte green, byte blue, int expected)
    {
        Assert.Equal(expected, Rgb565.Pack(new RgbColor(red, green, blue)));
    }

    [Fact]
    public void WriteBigEndian_puts_the_high_byte_first()
    {
        var destination = new byte[2];

        Rgb565.WriteBigEndian(new RgbColor(0xFF, 0x4D, 0x00), destination);

        Assert.Equal([0xFA, 0x60], destination);
    }

    [Theory]
    [InlineData(0xFF, 0xFF, 0xFF)]
    [InlineData(0x00, 0x00, 0x00)]
    [InlineData(0xFF, 0x00, 0x00)]
    public void Unpack_returns_colors_that_survive_packing_unchanged(byte red, byte green, byte blue)
    {
        var color = new RgbColor(red, green, blue);

        Assert.Equal(color, Rgb565.Unpack(Rgb565.Pack(color)));
    }

    [Fact]
    public void Unpack_shows_the_precision_lost_in_packing()
    {
        Assert.Equal(new RgbColor(0x84, 0x82, 0x84), Rgb565.Unpack(Rgb565.Pack(new RgbColor(0x87, 0x83, 0x87))));
    }
}
