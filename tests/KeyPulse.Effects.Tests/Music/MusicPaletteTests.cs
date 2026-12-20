using KeyPulse.Core.Lighting;
using KeyPulse.Effects.Music;

namespace KeyPulse.Effects.Tests.Music;

public sealed class MusicPaletteTests
{
    [Fact]
    public void Gradient_ends_are_the_first_and_last_colors()
    {
        var palette = MusicPalette.Lofi;

        Assert.Equal(palette.Gradient[0], palette.AtLevel(0));
        Assert.Equal(palette.Gradient[^1], palette.AtLevel(1));
        Assert.Equal(palette.Gradient[^1], palette.AtLevel(5));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(90)]
    [InlineData(200)]
    [InlineData(359)]
    [InlineData(-45)]
    public void Lofi_cycling_stays_warm(double hue)
    {
        var color = MusicPalette.Lofi.AtPhase(hue);

        Assert.True(color.Red >= color.Green && color.Green >= color.Blue, $"{color} is not warm");
    }

    [Fact]
    public void Classic_cycling_walks_the_rainbow()
    {
        Assert.Equal("0000FF", MusicPalette.Classic.AtPhase(240).ToString());
    }

    [Fact]
    public void Unknown_names_fall_back_to_classic()
    {
        Assert.Same(MusicPalette.Classic, MusicPalette.Find("nope"));
        Assert.Same(MusicPalette.Lofi, MusicPalette.Find("lofi"));
    }

    [Fact]
    public void Lofi_spectrum_is_drawn_in_warm_tones()
    {
        var effect = new SpectrumColumnsEffect();
        var context = TestFrames.Context(TestFrames.Audio(Enumerable.Repeat(1f, 16).ToArray())) with { Palette = MusicPalette.Lofi };

        var frame = effect.Render(context);

        Assert.All(frame.Where(color => color != RgbColor.Black), color => Assert.True(color.Red >= color.Green && color.Green >= color.Blue));
    }
}
