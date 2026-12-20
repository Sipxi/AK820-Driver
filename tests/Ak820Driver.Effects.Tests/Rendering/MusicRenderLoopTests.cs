using Ak820Driver.Core.Audio;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Effects.Music;
using Ak820Driver.Effects.Rendering;

namespace Ak820Driver.Effects.Tests.Rendering;

public sealed class MusicRenderLoopTests
{
    [Fact]
    public void Sends_one_frame_per_tick_while_music_plays()
    {
        var sink = new RecordingSink();
        var loop = new MusicRenderLoop(TestFrames.AnsiLayout, new BassPulseEffect(), _ => Playing, sink, new CountingClock(ticks: 5), Instant());

        var statistics = loop.Run(CancellationToken.None);

        Assert.Equal(5, sink.Frames.Count);
        Assert.Equal(5, statistics.SentFrames);
        Assert.All(sink.Frames, frame => Assert.Equal(TestFrames.AnsiLayout.Keys.Count, frame.Count));
    }

    [Fact]
    public void Sends_nothing_while_silent_so_the_keyboard_shows_its_own_effect()
    {
        var sink = new RecordingSink();
        var loop = new MusicRenderLoop(TestFrames.AnsiLayout, new BassPulseEffect(), _ => AudioFeatures.Silence(16), sink, new CountingClock(ticks: 4), Instant());

        var statistics = loop.Run(CancellationToken.None);

        Assert.Empty(sink.Frames);
        Assert.Equal(4, statistics.SilentFrames);
    }

    [Fact]
    public void Brightness_dims_every_sent_frame()
    {
        var sink = new RecordingSink();
        var loop = new MusicRenderLoop(TestFrames.AnsiLayout, new BassPulseEffect(), _ => Playing, sink, new CountingClock(ticks: 1), Instant())
        {
            Brightness = 0,
        };

        loop.Run(CancellationToken.None);

        Assert.All(sink.Frames.Single(), color => Assert.Equal(RgbColor.Black, color));
    }

    [Fact]
    public void Background_lights_keys_the_effect_leaves_dark()
    {
        var sink = new RecordingSink();
        var quietBands = TestFrames.Audio(new float[16]);
        var loop = new MusicRenderLoop(TestFrames.AnsiLayout, new SpectrumColumnsEffect(), _ => quietBands, sink, new CountingClock(ticks: 1), Instant())
        {
            Palette = MusicPalette.Lofi,
            Background = 0.5,
        };

        loop.Run(CancellationToken.None);

        Assert.All(sink.Frames.Single(), color => Assert.Equal(MusicPalette.Lofi.Background!.Value.Scale(0.5), color));
    }

    [Fact]
    public void Classic_palette_has_no_background_even_when_one_is_set()
    {
        var sink = new RecordingSink();
        var quietBands = TestFrames.Audio(new float[16]);
        var loop = new MusicRenderLoop(TestFrames.AnsiLayout, new SpectrumColumnsEffect(), _ => quietBands, sink, new CountingClock(ticks: 1), Instant())
        {
            Palette = MusicPalette.Classic,
            Background = 0.5,
        };

        loop.Run(CancellationToken.None);

        Assert.All(sink.Frames.Single(), color => Assert.Equal(RgbColor.Black, color));
    }

    private static SilenceTransition Instant() =>
        new(new RgbColor[TestFrames.AnsiLayout.Keys.Count], TimeSpan.Zero, TimeSpan.Zero);

    private static AudioFeatures Playing => TestFrames.Audio(Enumerable.Repeat(0.5f, 16).ToArray(), bass: 0.5f);

    private sealed class RecordingSink : IFrameSink
    {
        public List<IReadOnlyList<RgbColor>> Frames { get; } = [];

        public void Send(IReadOnlyList<RgbColor> colorsInLedOrder) => Frames.Add(colorsInLedOrder);
    }

    private sealed class CountingClock(int ticks) : IFrameClock
    {
        private int remaining = ticks;

        public TimeSpan Interval => TimeSpan.FromMilliseconds(33);

        public bool WaitForNextFrame(CancellationToken cancellationToken) => remaining-- > 0;
    }
}
