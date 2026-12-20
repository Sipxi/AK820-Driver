using Ak820Driver.Core.Lighting;
using Ak820Driver.Effects.Rendering;

namespace Ak820Driver.Effects.Tests.Rendering;

public sealed class SilenceTransitionTests
{
    private static readonly RgbColor Orange = new(0xFF, 0x4D, 0x00);
    private static readonly RgbColor Blue = new(0x00, 0x00, 0xFF);
    private static readonly TimeSpan Tick = TimeSpan.FromMilliseconds(100);

    [Fact]
    public void Nothing_is_sent_before_any_music()
    {
        var transition = Create();

        Assert.Null(transition.NextFrame(null, Tick));
    }

    [Fact]
    public void Music_fades_in_from_the_resting_color()
    {
        var transition = Create();

        var first = transition.NextFrame([Blue], Tick)!;
        var second = transition.NextFrame([Blue], Tick)!;
        var settled = transition.NextFrame([Blue], Tick)!;

        Assert.True(first[0].Red > second[0].Red);
        Assert.Equal(Blue, settled[0]);
    }

    [Fact]
    public void Silence_fades_back_to_the_resting_color_and_then_stops_sending()
    {
        var transition = Create();
        for (var tick = 0; tick < 3; tick++)
        {
            transition.NextFrame([Blue], Tick);
        }

        var fading = new List<RgbColor[]?>();
        for (var tick = 0; tick < 6; tick++)
        {
            fading.Add(transition.NextFrame(null, Tick));
        }

        Assert.NotNull(fading[0]);
        Assert.True(fading[2]![0].Red > fading[0]![0].Red);
        Assert.Null(fading[^1]);
    }

    private static SilenceTransition Create() =>
        new([Orange], fadeIn: TimeSpan.FromMilliseconds(300), fadeOut: TimeSpan.FromMilliseconds(500));
}
