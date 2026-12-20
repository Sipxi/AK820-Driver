using Ak820Driver.Core.Lighting;

namespace Ak820Driver.Core.Tests.Lighting;

public sealed class RgbColorTests
{
    [Theory]
    [InlineData(0, "FF0000")]
    [InlineData(120, "00FF00")]
    [InlineData(240, "0000FF")]
    [InlineData(60, "FFFF00")]
    [InlineData(-120, "0000FF")]
    [InlineData(480, "00FF00")]
    public void FromHsv_gives_the_primary_and_secondary_colors(double hue, string expected)
    {
        Assert.Equal(expected, RgbColor.FromHsv(hue, 1, 1).ToString());
    }

    [Fact]
    public void FromHsv_with_no_saturation_is_gray()
    {
        Assert.Equal("808080", RgbColor.FromHsv(200, 0, 0.5).ToString());
    }

    [Fact]
    public void Scale_dims_and_clamps()
    {
        var orange = new RgbColor(0xFF, 0x80, 0x00);

        Assert.Equal("804000", orange.Scale(0.5).ToString());
        Assert.Equal(orange, orange.Scale(3));
        Assert.Equal(RgbColor.Black, orange.Scale(-1));
    }

    [Theory]
    [InlineData("#00A0ff", 0x00, 0xA0, 0xFF)]
    [InlineData("123456", 0x12, 0x34, 0x56)]
    public void TryParseHex_reads_rrggbb(string text, byte red, byte green, byte blue)
    {
        Assert.True(RgbColor.TryParseHex(text, out var color));
        Assert.Equal(new RgbColor(red, green, blue), color);
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("GG0000")]
    public void TryParseHex_rejects_bad_input(string text)
    {
        Assert.False(RgbColor.TryParseHex(text, out _));
    }
}
