using Ak820Driver.Core.Media;

namespace Ak820Driver.Core.Tests.Media;

public sealed class NowPlayingUpdateGateTests
{
    private static readonly DateTimeOffset Start = new(2026, 12, 22, 12, 0, 0, TimeSpan.Zero);
    private static readonly MediaTrack SongA = new("Song A", "Artist", IsPlaying: true);
    private static readonly MediaTrack SongB = new("Song B", "Artist", IsPlaying: true);
    private static readonly MediaTrack SongC = new("Song C", "Artist", IsPlaying: true);

    private static DateTimeOffset At(double seconds) => Start.AddSeconds(seconds);

    [Fact]
    public void A_track_is_sent_once_it_has_played_for_five_seconds()
    {
        var gate = new NowPlayingUpdateGate(TimeSpan.FromSeconds(30));

        Assert.False(gate.ShouldSend(SongA, At(0)));
        Assert.False(gate.ShouldSend(SongA, At(4.9)));
        Assert.True(gate.ShouldSend(SongA, At(5)));
        Assert.False(gate.ShouldSend(SongA, At(6)));
    }

    [Fact]
    public void Skipped_tracks_are_never_sent()
    {
        var gate = new NowPlayingUpdateGate(TimeSpan.FromSeconds(30));

        gate.ShouldSend(SongA, At(0));
        gate.ShouldSend(SongB, At(2));
        Assert.False(gate.ShouldSend(SongC, At(4)));
        Assert.True(gate.ShouldSend(SongC, At(9)));
    }

    [Fact]
    public void A_new_track_within_the_interval_waits_and_then_goes_out()
    {
        var gate = new NowPlayingUpdateGate(TimeSpan.FromSeconds(30));
        gate.ShouldSend(SongA, At(0));
        Assert.True(gate.ShouldSend(SongA, At(5)));

        gate.ShouldSend(SongB, At(10));
        Assert.False(gate.ShouldSend(SongB, At(20)));
        Assert.True(gate.ShouldSend(SongB, At(35)));
    }

    [Fact]
    public void Pausing_and_resuming_the_same_track_sends_nothing()
    {
        var gate = new NowPlayingUpdateGate(TimeSpan.FromSeconds(30));
        gate.ShouldSend(SongA, At(0));
        Assert.True(gate.ShouldSend(SongA, At(5)));

        Assert.False(gate.ShouldSend(SongA with { IsPlaying = false }, At(40)));
        gate.ShouldSend(SongA, At(50));
        Assert.False(gate.ShouldSend(SongA, At(60)));
    }

    [Fact]
    public void Nothing_playing_sends_nothing()
    {
        var gate = new NowPlayingUpdateGate(TimeSpan.FromSeconds(30));

        Assert.False(gate.ShouldSend(null, At(0)));
        Assert.False(gate.ShouldSend(null, At(100)));
    }

    [Fact]
    public void A_failed_upload_is_tried_again_after_the_interval()
    {
        var gate = new NowPlayingUpdateGate(TimeSpan.FromSeconds(30));
        gate.ShouldSend(SongA, At(0));
        Assert.True(gate.ShouldSend(SongA, At(5)));

        gate.Forget();

        Assert.False(gate.ShouldSend(SongA, At(10)));
        Assert.True(gate.ShouldSend(SongA, At(35)));
    }

    [Fact]
    public void A_longer_interval_set_later_applies_at_once()
    {
        var gate = new NowPlayingUpdateGate(TimeSpan.FromSeconds(30));
        gate.ShouldSend(SongA, At(0));
        gate.ShouldSend(SongA, At(5));
        gate.MinimumInterval = TimeSpan.FromMinutes(2);

        gate.ShouldSend(SongB, At(10));
        Assert.False(gate.ShouldSend(SongB, At(60)));
        Assert.True(gate.ShouldSend(SongB, At(125)));
    }
}
