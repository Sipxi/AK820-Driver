using Ak820Driver.Core.Lighting;
using Ak820Driver.Effects.Music;

namespace Ak820Driver.Effects.Tests.Music;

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

    [Fact]
    public void Spectrum_bars_get_darker_as_the_background_gets_brighter()
    {
        var effect = new SpectrumColumnsEffect();
        var fullBands = TestFrames.Audio(Enumerable.Repeat(1f, 16).ToArray());
        var escape = TestFrames.AnsiLayout.IndexOf("Esc");

        var withoutBackground = effect.Render(TestFrames.Context(fullBands) with { Palette = MusicPalette.Lofi, Background = 0 });
        var withFullBackground = effect.Render(TestFrames.Context(fullBands) with { Palette = MusicPalette.Lofi, Background = 1 });

        Assert.True(Luminance(withFullBackground[escape]) < Luminance(withoutBackground[escape]) / 2);
    }

    [Fact]
    public void Spectrum_shows_the_background_where_there_is_no_bar()
    {
        var effect = new SpectrumColumnsEffect();
        var context = TestFrames.Context(TestFrames.Audio(new float[16])) with { Palette = MusicPalette.Lofi, Background = 0.5 };

        var frame = effect.Render(context);

        Assert.All(frame, color => Assert.Equal(context.BackgroundGlow, color));
    }

    private static double Luminance(RgbColor color) => 0.299 * color.Red + 0.587 * color.Green + 0.114 * color.Blue;
}
