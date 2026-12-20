using Ak820Driver.Core.Lighting;

namespace Ak820Driver.Core.Tests.Lighting;

public sealed class LedColorCorrectionTests
{
    [Fact]
    public void None_keeps_every_channel_value()
    {
        for (var level = 0; level <= 255; level++)
        {
            var color = new RgbColor((byte)level, (byte)level, (byte)level);
            Assert.Equal(color, LedColorCorrection.None.Apply(color));
        }
    }

    [Fact]
    public void Off_and_full_brightness_stay_unchanged()
    {
        var correction = new LedColorCorrection(0.5, 0.7);
        var white = new RgbColor(255, 255, 255);

        Assert.Equal(RgbColor.Black, correction.Apply(RgbColor.Black));
        Assert.Equal(white, correction.Apply(white));
    }

    [Fact]
    public void Dim_red_and_blue_are_lifted_by_their_own_gamma_and_green_is_kept()
    {
        var corrected = new LedColorCorrection(0.5, 1).Apply(new RgbColor(64, 64, 64));

        Assert.Equal(new RgbColor(128, 64, 64), corrected);
    }
}
