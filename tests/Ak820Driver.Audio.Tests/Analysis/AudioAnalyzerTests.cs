using Ak820Driver.Audio.Analysis;
using Ak820Driver.Core.Audio;

namespace Ak820Driver.Audio.Tests.Analysis;

public sealed class AudioAnalyzerTests
{
    private const int UpdatesPerSecond = 30;
    private const int WindowLength = 2048;
    private static readonly TimeSpan FrameTime = TimeSpan.FromSeconds(1.0 / UpdatesPerSecond);

    [Fact]
    public void Silence_is_reported_after_one_second()
    {
        var analyzer = new AudioAnalyzer(Signals.SampleRate, bandCount: 16, UpdatesPerSecond);

        var early = analyzer.Analyze(Signals.Silence(WindowLength), FrameTime);
        for (var frame = 0; frame < UpdatesPerSecond; frame++)
        {
            analyzer.Analyze(Signals.Silence(WindowLength), FrameTime);
        }

        var later = analyzer.Analyze(Signals.Silence(WindowLength), FrameTime);

        Assert.True(early.IsSilent, "starts silent until sound arrives");
        Assert.True(later.IsSilent);
        Assert.Equal(0, later.Level);
    }

    [Fact]
    public void Music_ends_silence_immediately()
    {
        var analyzer = new AudioAnalyzer(Signals.SampleRate, bandCount: 16, UpdatesPerSecond);
        analyzer.Analyze(Signals.Silence(WindowLength), FrameTime);

        var features = analyzer.Analyze(Signals.Sine(440, WindowLength, amplitude: 0.3), FrameTime);

        Assert.False(features.IsSilent);
        Assert.True(features.Level > 0.5f);
    }

    [Fact]
    public void Bass_kicks_raise_bass_and_trigger_beats()
    {
        var analyzer = new AudioAnalyzer(Signals.SampleRate, bandCount: 16, UpdatesPerSecond);
        var beats = 0;
        var loudestBass = 0f;

        for (var frame = 0; frame < UpdatesPerSecond * 4; frame++)
        {
            var isKickFrame = frame % 15 == 0;
            var window = isKickFrame
                ? Signals.Sine(55, WindowLength, amplitude: 0.8)
                : Signals.Noise(WindowLength, amplitude: 0.02, seed: frame);
            var features = analyzer.Analyze(window, FrameTime);
            beats += features.IsBeat ? 1 : 0;
            loudestBass = Math.Max(loudestBass, features.Bass);
        }

        Assert.InRange(beats, 5, 8);
        Assert.True(loudestBass > 0.7f);
    }

    [Fact]
    public void High_tone_lights_high_bands_more_than_low_bands()
    {
        var analyzer = new AudioAnalyzer(Signals.SampleRate, bandCount: 16, UpdatesPerSecond);
        var features = analyzer.Analyze(Signals.Silence(WindowLength), FrameTime);
        for (var frame = 0; frame < 10; frame++)
        {
            features = analyzer.Analyze(Signals.Sine(6000, WindowLength, amplitude: 0.5, startSample: frame * 1600), FrameTime);
        }

        Assert.True(features.Bands.Skip(12).Max() > 0.8f);
        Assert.True(features.Bands.Take(4).Max() < 0.3f);
    }

    [Fact]
    public void Higher_sensitivity_lights_a_quiet_band_brighter()
    {
        var neutral = SteadyMidBand(sensitivity: 1);
        var sensitive = SteadyMidBand(sensitivity: 3);

        Assert.True(sensitive > neutral);
    }

    [Fact]
    public void Tuning_is_clamped_to_its_range()
    {
        var analyzer = new AudioAnalyzer(Signals.SampleRate, bandCount: 16, UpdatesPerSecond)
        {
            Tuning = new AnalyzerTuning(Sensitivity: 100, Release: TimeSpan.FromSeconds(30)),
        };

        Assert.Equal(AnalyzerTuning.MaximumSensitivity, analyzer.Tuning.Sensitivity);
        Assert.Equal(TimeSpan.FromSeconds(2), analyzer.Tuning.Release);
    }

    private static float SteadyMidBand(double sensitivity)
    {
        var analyzer = new AudioAnalyzer(Signals.SampleRate, bandCount: 16, UpdatesPerSecond)
        {
            Tuning = AnalyzerTuning.Default with { Sensitivity = sensitivity },
        };
        var loud = Signals.Sine(1000, WindowLength, amplitude: 0.8);
        var quiet = Signals.Sine(1000, WindowLength, amplitude: 0.2);
        analyzer.Analyze(loud, FrameTime);
        var features = analyzer.Analyze(quiet, FrameTime);
        for (var frame = 0; frame < 5; frame++)
        {
            features = analyzer.Analyze(quiet, FrameTime);
        }

        return features.Bands.Max();
    }
}
