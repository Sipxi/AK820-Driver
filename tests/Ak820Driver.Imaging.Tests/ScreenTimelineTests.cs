namespace Ak820Driver.Imaging.Tests;

public sealed class ScreenTimelineTests
{
    private static TimeSpan Milliseconds(double value) => TimeSpan.FromMilliseconds(value);

    [Fact]
    public void A_still_picture_is_one_frame_without_delay()
    {
        var plan = ScreenTimeline.Plan([TimeSpan.Zero], maxFrames: 132);

        Assert.Equal([new TimelineFrame(0, TimeSpan.Zero)], plan);
    }

    [Fact]
    public void An_animation_within_the_limit_keeps_every_frame_and_delay()
    {
        var plan = ScreenTimeline.Plan([Milliseconds(40), Milliseconds(80), Milliseconds(120)], maxFrames: 132);

        Assert.Equal([new(0, Milliseconds(40)), new(1, Milliseconds(80)), new(2, Milliseconds(120))], plan);
    }

    [Fact]
    public void Delays_under_20_ms_play_as_100_ms_like_in_browsers()
    {
        var plan = ScreenTimeline.Plan([TimeSpan.Zero, Milliseconds(10), Milliseconds(20)], maxFrames: 132);

        Assert.Equal([Milliseconds(100), Milliseconds(100), Milliseconds(20)], plan.Select(frame => frame.Delay));
    }

    [Fact]
    public void Too_many_frames_are_thinned_evenly_and_the_loop_keeps_its_length()
    {
        var sourceDelays = Enumerable.Repeat(Milliseconds(20), 300).ToArray();

        var plan = ScreenTimeline.Plan(sourceDelays, maxFrames: 132);

        Assert.InRange(plan.Count, 120, 132);
        Assert.Equal(Milliseconds(6000), plan.Aggregate(TimeSpan.Zero, (sum, frame) => sum + frame.Delay));
        Assert.Equal(0, plan[0].SourceIndex);
        Assert.True(plan.Zip(plan.Skip(1)).All(pair => pair.First.SourceIndex < pair.Second.SourceIndex));
        Assert.True(plan.Max(frame => frame.Delay) <= Milliseconds(60));
    }

    [Fact]
    public void A_frame_longer_than_the_keyboard_holds_is_repeated_when_frames_are_left()
    {
        var plan = ScreenTimeline.Plan([Milliseconds(1200), Milliseconds(100)], maxFrames: 10);

        Assert.Equal([new(0, Milliseconds(400)), new(0, Milliseconds(400)), new(0, Milliseconds(400)), new(1, Milliseconds(100))], plan);
    }

    [Fact]
    public void A_long_frame_stays_single_when_no_frames_are_left()
    {
        var plan = ScreenTimeline.Plan([Milliseconds(1200), Milliseconds(100)], maxFrames: 2);

        Assert.Equal([new(0, Milliseconds(1200)), new(1, Milliseconds(100))], plan);
    }
}
