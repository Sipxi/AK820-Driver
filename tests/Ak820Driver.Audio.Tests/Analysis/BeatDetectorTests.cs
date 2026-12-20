using Ak820Driver.Audio.Analysis;

namespace Ak820Driver.Audio.Tests.Analysis;

public sealed class BeatDetectorTests
{
    private const int UpdatesPerSecond = 30;
    private static readonly TimeSpan FrameTime = TimeSpan.FromSeconds(1.0 / UpdatesPerSecond);

    [Fact]
    public void Kick_every_half_second_is_found_once_per_kick()
    {
        var detector = new BeatDetector(UpdatesPerSecond, TimeSpan.FromMilliseconds(200));
        var beatFrames = new List<int>();

        for (var frame = 0; frame < UpdatesPerSecond * 4; frame++)
        {
            var energy = frame % 15 == 0 ? 1f : 0.1f + 0.02f * (frame % 3);
            if (detector.Update(energy, FrameTime))
            {
                beatFrames.Add(frame);
            }
        }

        Assert.Equal([30, 45, 60, 75, 90, 105], beatFrames);
    }

    [Fact]
    public void Steady_energy_has_no_beats()
    {
        var detector = new BeatDetector(UpdatesPerSecond, TimeSpan.FromMilliseconds(200));

        var beats = Enumerable.Range(0, UpdatesPerSecond * 3).Count(_ => detector.Update(0.5f, FrameTime));

        Assert.Equal(0, beats);
    }

    [Fact]
    public void Hits_closer_than_the_minimum_gap_count_once()
    {
        var detector = new BeatDetector(UpdatesPerSecond, TimeSpan.FromMilliseconds(200));
        for (var frame = 0; frame < UpdatesPerSecond; frame++)
        {
            detector.Update(0.1f, FrameTime);
        }

        var first = detector.Update(1f, FrameTime);
        detector.Update(0.1f, FrameTime);
        var second = detector.Update(1f, FrameTime);

        Assert.True(first);
        Assert.False(second);
    }
}
