using Ak820Driver.Audio.Analysis;

namespace Ak820Driver.Audio.Tests.Analysis;

public sealed class SpectrumAnalyzerTests
{
    private readonly SpectrumAnalyzer analyzer = new(2048, Signals.SampleRate, bandCount: 16);

    [Theory]
    [InlineData(60)]
    [InlineData(1000)]
    [InlineData(8000)]
    public void Sine_peaks_in_the_band_around_its_frequency(double frequency)
    {
        var bands = new float[analyzer.BandCount];

        analyzer.Analyze(Signals.Sine(frequency, 2048), bands);

        var loudestBand = Array.IndexOf(bands, bands.Max());
        var nearestBand = Enumerable.Range(0, analyzer.BandCount)
            .MinBy(band => Math.Abs(Math.Log(analyzer.BandCenterFrequency(band) / frequency)));
        Assert.InRange(loudestBand, nearestBand - 1, nearestBand + 1);
        Assert.InRange(bands.Max(), 0.5f, 1.5f);
    }

    [Fact]
    public void Silence_gives_zero_bands()
    {
        var bands = new float[analyzer.BandCount];

        analyzer.Analyze(Signals.Silence(2048), bands);

        Assert.All(bands, value => Assert.Equal(0, value));
    }

    [Fact]
    public void Band_centers_rise_from_low_to_high()
    {
        var centers = Enumerable.Range(0, analyzer.BandCount).Select(analyzer.BandCenterFrequency).ToArray();

        Assert.Equal(centers.Order(), centers);
        Assert.Equal(centers.Length, centers.Distinct().Count());
    }
}
