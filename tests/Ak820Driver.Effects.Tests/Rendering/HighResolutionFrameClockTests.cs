using System.Diagnostics;
using Ak820Driver.Effects.Rendering;

namespace Ak820Driver.Effects.Tests.Rendering;

public sealed class HighResolutionFrameClockTests
{
    [Fact]
    public void Sixty_frames_at_60_fps_take_about_one_second()
    {
        using var clock = new HighResolutionFrameClock(framesPerSecond: 60);
        var stopwatch = Stopwatch.StartNew();

        for (var frame = 0; frame < 60; frame++)
        {
            clock.WaitForNextFrame(CancellationToken.None);
        }

        Assert.InRange(stopwatch.Elapsed.TotalSeconds, 0.95, 1.10);
    }

    [Fact]
    public void Cancellation_ends_the_wait()
    {
        using var clock = new HighResolutionFrameClock(framesPerSecond: 1);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        Assert.False(clock.WaitForNextFrame(cancellation.Token));
    }
}
