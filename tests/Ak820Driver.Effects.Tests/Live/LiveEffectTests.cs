using Ak820Driver.Core.Audio;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Effects.Live;

namespace Ak820Driver.Effects.Tests.Live;

public sealed class LiveEffectTests
{
    private static readonly RgbColor Red = new(255, 0, 0);
    private static readonly RgbColor Blue = new(0, 0, 255);

    [Fact]
    public void Ambient_keys_take_the_color_of_their_side_of_the_screen()
    {
        var effect = new ScreenAmbientEffect(() => new ScreenColors(2, 1, [Red, Blue]));

        var frame = effect.Render(ContextAt(TimeSpan.Zero, elapsed: TimeSpan.FromSeconds(10)));

        Assert.Equal(Red, frame[KeyAt("Esc")]);
        Assert.Equal(Blue, frame[KeyAt("Home")]);
    }

    [Fact]
    public void Ambient_colors_change_gradually()
    {
        var effect = new ScreenAmbientEffect(() => new ScreenColors(1, 1, [Red]));

        var first = effect.Render(ContextAt(TimeSpan.Zero))[0].Red;
        var second = effect.Render(ContextAt(TestFrames.FrameTime))[0].Red;

        Assert.InRange(first, 1, 100);
        Assert.InRange(second, first + 1, 200);
    }

    [Fact]
    public void Ambient_is_dark_before_the_first_capture()
    {
        Assert.All(new ScreenAmbientEffect(() => null).Render(ContextAt(TimeSpan.Zero)), color => Assert.Equal(RgbColor.Black, color));
    }

    [Fact]
    public void Monitor_bars_are_as_long_as_the_load()
    {
        var effect = new SystemMonitorEffect(() => new SystemLoad(0.5, 1, null));

        var frame = effect.Render(ContextAt(TimeSpan.Zero, elapsed: TimeSpan.FromMinutes(1)));

        Assert.NotEqual(RgbColor.Black, frame[KeyAt("F6")]);
        Assert.Equal(RgbColor.Black, frame[KeyAt("F7")]);
        Assert.Equal(new RgbColor(0, 255, 0), frame[KeyAt("1 !")]);
        Assert.Equal(Red, frame[KeyAt("0 )")]);
        Assert.Equal(RgbColor.Black, frame[KeyAt("Q")]);
    }

    [Fact]
    public void A_ring_starts_at_the_pressed_key_spreads_and_fades()
    {
        var effect = new KeyRippleEffect();
        effect.Press(KeyAt("G"));

        var start = effect.Render(ContextAt(TimeSpan.Zero));
        var later = effect.Render(ContextAt(TimeSpan.FromMilliseconds(300)));
        var end = effect.Render(ContextAt(TimeSpan.FromSeconds(2)));

        Assert.NotEqual(RgbColor.Black, start[KeyAt("G")]);
        Assert.Equal(RgbColor.Black, start[KeyAt("Esc")]);
        Assert.Equal(RgbColor.Black, later[KeyAt("G")]);
        Assert.NotEqual(RgbColor.Black, later[KeyAt("L")]);
        Assert.All(end, color => Assert.Equal(RgbColor.Black, color));
    }

    private static int KeyAt(string name) => TestFrames.AnsiLayout.IndexOf(name) is var position and >= 0 ? position : throw new ArgumentException(name);

    private static EffectFrameContext ContextAt(TimeSpan time, TimeSpan? elapsed = null) =>
        new(TestFrames.AnsiLayout, AudioFeatures.Silence(0), time, elapsed ?? TestFrames.FrameTime);
}
