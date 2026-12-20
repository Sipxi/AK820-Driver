using Ak820Driver.Core.Lighting;
using Ak820Driver.Effects.Music;

namespace Ak820Driver.Effects.Tests.Music;

public sealed class BassPulseEffectTests
{
    [Fact]
    public void Silence_is_dark()
    {
        var frame = new BassPulseEffect().Render(TestFrames.Context(TestFrames.Audio(new float[16], isSilent: true)));

        Assert.All(frame, color => Assert.Equal(RgbColor.Black, color));
    }

    [Fact]
    public void Beat_flashes_bright_and_then_fades()
    {
        var effect = new BassPulseEffect();

        var onBeat = effect.Render(TestFrames.Context(TestFrames.Audio(new float[16], bass: 0.1f, isBeat: true)))[0];
        RgbColor later = default;
        for (var frame = 0; frame < 15; frame++)
        {
            later = effect.Render(TestFrames.Context(TestFrames.Audio(new float[16], bass: 0.1f)))[0];
        }

        Assert.True(Brightness(onBeat) > 0.9);
        Assert.True(Brightness(later) < 0.3);
    }

    [Fact]
    public void Every_key_gets_the_same_color()
    {
        var frame = new BassPulseEffect().Render(TestFrames.Context(TestFrames.Audio(new float[16], bass: 0.6f)));

        Assert.Single(frame.Distinct());
    }

    private static double Brightness(RgbColor color) => Math.Max(color.Red, Math.Max(color.Green, color.Blue)) / 255.0;
}
