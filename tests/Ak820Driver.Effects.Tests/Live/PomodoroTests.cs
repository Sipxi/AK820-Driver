using Ak820Driver.Core.Audio;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Effects.Live;

namespace Ak820Driver.Effects.Tests.Live;

public sealed class PomodoroTests
{
    private readonly ManualTime time = new();
    private readonly PomodoroTimer timer;

    public PomodoroTests()
    {
        timer = new PomodoroTimer(time);
        timer.SetDurations(TimeSpan.FromMinutes(20), TimeSpan.FromMinutes(5));
    }

    [Fact]
    public void Counts_only_while_running()
    {
        time.Advance(TimeSpan.FromMinutes(3));
        timer.Start();
        time.Advance(TimeSpan.FromMinutes(5));
        timer.Pause();
        time.Advance(TimeSpan.FromMinutes(30));

        var status = timer.Read();

        Assert.False(status.IsRunning);
        Assert.Equal(TimeSpan.FromMinutes(15), status.Remaining);
        Assert.Equal(0.75, status.RemainingShare, precision: 6);
    }

    [Fact]
    public void The_break_follows_the_focus_phase_by_itself()
    {
        timer.Start();
        time.Advance(TimeSpan.FromMinutes(21));

        var status = timer.Read();

        Assert.Equal(PomodoroPhase.Break, status.Phase);
        Assert.True(status.IsRunning);
        Assert.Equal(TimeSpan.FromMinutes(4), status.Remaining);
        Assert.Equal(TimeSpan.FromMinutes(1), status.SincePhaseEnded);
    }

    [Fact]
    public void After_the_break_it_stops_even_if_nobody_looked_in_between()
    {
        timer.Start();
        time.Advance(TimeSpan.FromHours(8));

        var status = timer.Read();

        Assert.Equal(PomodoroPhase.Focus, status.Phase);
        Assert.False(status.IsRunning);
        Assert.Equal(TimeSpan.FromMinutes(20), status.Remaining);
    }

    [Fact]
    public void Pausing_and_continuing_keeps_the_phase_end_right()
    {
        timer.Start();
        time.Advance(TimeSpan.FromMinutes(10));
        timer.Pause();
        time.Advance(TimeSpan.FromMinutes(10));
        timer.Start();
        time.Advance(TimeSpan.FromMinutes(11));

        Assert.Equal(TimeSpan.FromMinutes(4), timer.Read().Remaining);
    }

    [Fact]
    public void Reset_gives_a_full_stopped_focus_phase()
    {
        timer.Start();
        time.Advance(TimeSpan.FromMinutes(21));
        timer.Reset();

        Assert.Equal(new PomodoroStatus(PomodoroPhase.Focus, false, TimeSpan.FromMinutes(20), 1, null), timer.Read());
    }

    [Fact]
    public void The_board_pulses_when_a_phase_ends_and_then_shows_only_the_bar()
    {
        var effect = new PomodoroEffect(timer);
        var space = TestFrames.AnsiLayout.IndexOf("Spacebar");
        timer.Start();

        time.Advance(TimeSpan.FromMinutes(20) + TimeSpan.FromSeconds(0.75));
        var pulsing = effect.Render(Context());
        time.Advance(TimeSpan.FromSeconds(10));
        var settled = effect.Render(Context());

        Assert.NotEqual(RgbColor.Black, pulsing[space]);
        Assert.Equal(RgbColor.Black, settled[space]);
        Assert.NotEqual(RgbColor.Black, settled[TestFrames.AnsiLayout.IndexOf("F1")]);
    }

    private static EffectFrameContext Context() => TestFrames.Context(AudioFeatures.Silence(0));

    private sealed class ManualTime : TimeProvider
    {
        private long timestamp;

        public override long TimestampFrequency => TimeSpan.TicksPerSecond;

        public override long GetTimestamp() => timestamp;

        public void Advance(TimeSpan duration) => timestamp += duration.Ticks;
    }
}
