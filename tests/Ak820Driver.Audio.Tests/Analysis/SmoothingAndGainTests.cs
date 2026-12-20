using Ak820Driver.Audio.Analysis;

namespace Ak820Driver.Audio.Tests.Analysis;

public sealed class SmoothingAndGainTests
{
    private static readonly TimeSpan FrameTime = TimeSpan.FromMilliseconds(33);

    [Fact]
    public void Smoother_rises_faster_than_it_falls()
    {
        var smoother = new ExponentialSmoother(attack: TimeSpan.FromMilliseconds(15), release: TimeSpan.FromMilliseconds(180));

        var afterRise = smoother.Update(1, FrameTime);
        var afterFall = smoother.Update(0, FrameTime);

        Assert.True(afterRise > 0.85f);
        Assert.True(afterFall > 0.6f);
    }

    [Fact]
    public void Gain_brings_a_quiet_steady_signal_to_full_scale()
    {
        var gain = AdaptiveGain.WithDefaults(noiseFloor: 0.001f);

        var normalized = 0f;
        for (var frame = 0; frame < 30; frame++)
        {
            normalized = gain.Normalize(0.05f, FrameTime);
        }

        Assert.True(normalized > 0.95f);
    }

    [Fact]
    public void Gain_does_not_amplify_input_below_the_noise_floor()
    {
        var gain = AdaptiveGain.WithDefaults(noiseFloor: 0.01f);

        var normalized = gain.Normalize(0.0005f, FrameTime);

        Assert.True(normalized < 0.1f);
    }

    [Fact]
    public void Gain_adapts_down_after_a_loud_peak()
    {
        var gain = AdaptiveGain.WithDefaults(noiseFloor: 0.001f);
        gain.Normalize(1f, FrameTime);
        gain.Normalize(1f, FrameTime);

        var justAfter = gain.Normalize(0.2f, FrameTime);
        var normalized = justAfter;
        for (var frame = 0; frame < 30 * 20; frame++)
        {
            normalized = gain.Normalize(0.2f, FrameTime);
        }

        Assert.True(justAfter < 0.5f);
        Assert.True(normalized > 0.9f);
    }
}
