using KeyPulse.Core.Lighting;
using KeyPulse.Effects.Music;

namespace KeyPulse.Effects.Tests.Music;

public sealed class MoreMusicEffectsTests
{
    [Fact]
    public void Ripple_starts_at_the_spacebar_and_moves_outward()
    {
        var effect = new BeatRippleEffect();
        var layout = TestFrames.AnsiLayout;
        var spacebar = layout.IndexOf("Spacebar");
        var escape = layout.IndexOf("Esc");

        var onBeat = effect.Render(At(TimeSpan.Zero, isBeat: true));
        var later = effect.Render(At(TimeSpan.FromMilliseconds(550), isBeat: false));

        Assert.True(Brightness(onBeat[spacebar]) > 0.9);
        Assert.True(Brightness(later[spacebar]) < 0.2);
        Assert.True(Brightness(later[escape]) > Brightness(onBeat[escape]));
    }

    [Fact]
    public void Ripple_without_beats_stays_dark()
    {
        var frame = new BeatRippleEffect().Render(At(TimeSpan.Zero, isBeat: false));

        Assert.All(frame, color => Assert.Equal(RgbColor.Black, color));
    }

    [Fact]
    public void Vu_meter_lights_the_middle_before_the_edges()
    {
        var layout = TestFrames.AnsiLayout;
        var audio = TestFrames.Audio(new float[16]) with { Level = 0.3f };

        var frame = new CenterVuEffect().Render(TestFrames.Context(audio));

        Assert.NotEqual(RgbColor.Black, frame[layout.IndexOf("T")]);
        Assert.Equal(RgbColor.Black, frame[layout.IndexOf("Esc")]);
        Assert.Equal(RgbColor.Black, frame[layout.IndexOf("PgUp")]);
    }

    [Fact]
    public void Sparkle_throws_sparks_on_a_beat_and_they_fade()
    {
        var effect = new SparkleEffect(new Random(7));

        var onBeat = effect.Render(TestFrames.Context(TestFrames.Audio(new float[16], isBeat: true)));
        var quiet = onBeat;
        for (var frame = 0; frame < 30; frame++)
        {
            quiet = effect.Render(TestFrames.Context(TestFrames.Audio(new float[16])));
        }

        Assert.InRange(onBeat.Count(color => color != RgbColor.Black), 1, 10);
        Assert.All(quiet, color => Assert.True(Brightness(color) < 0.1));
    }

    private static EffectFrameContext At(TimeSpan time, bool isBeat) =>
        new(TestFrames.AnsiLayout, TestFrames.Audio(new float[16], isBeat: isBeat), time, TestFrames.FrameTime);

    private static double Brightness(RgbColor color) => Math.Max(color.Red, Math.Max(color.Green, color.Blue)) / 255.0;
}
