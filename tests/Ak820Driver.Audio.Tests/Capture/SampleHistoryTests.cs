using Ak820Driver.Audio.Capture;

namespace Ak820Driver.Audio.Tests.Capture;

public sealed class SampleHistoryTests
{
    [Fact]
    public void Latest_samples_come_out_oldest_first_across_the_wrap()
    {
        var history = new SampleHistory(capacity: 4);
        history.Append([1, 2, 3]);
        history.Append([4, 5]);
        var latest = new float[3];

        history.CopyLatest(latest);

        Assert.Equal([3, 4, 5], latest);
    }

    [Fact]
    public void Missing_history_reads_as_silence()
    {
        var history = new SampleHistory(capacity: 4);
        history.Append([7]);
        var latest = new float[3];

        history.CopyLatest(latest);

        Assert.Equal([0, 0, 7], latest);
    }

    [Fact]
    public void Reset_clears_samples_and_sets_the_rate()
    {
        var history = new SampleHistory(capacity: 4);
        history.Append([1, 2, 3, 4]);

        history.Reset(sampleRate: 44100);
        var latest = new float[4];
        history.CopyLatest(latest);

        Assert.Equal(44100, history.SampleRate);
        Assert.All(latest, sample => Assert.Equal(0, sample));
    }
}
