using System.Collections.Concurrent;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Effects.Live;
using Ak820Driver.Effects.Rendering;

namespace Ak820Driver.Effects.Tests.Rendering;

public sealed class LiveEffectSessionTests
{
    [Fact]
    public async Task A_key_press_shows_up_in_the_streamed_frames()
    {
        var sink = new RecordingSink();
        var effect = new KeyRippleEffect();
        var position = TestFrames.AnsiLayout.IndexOf("A");
        using (var session = new LiveEffectSession(TestFrames.AnsiLayout, effect, sink, framesPerSecond: 60))
        {
            session.Start();
            effect.Press(position);
            await Task.Delay(300, TestContext.Current.CancellationToken);
        }

        Assert.Contains(sink.Frames, frame => frame[position] != RgbColor.Black);
    }

    private sealed class RecordingSink : IFrameSink
    {
        public ConcurrentBag<RgbColor[]> Frames { get; } = [];

        public void Send(IReadOnlyList<RgbColor> colorsInLedOrder) => Frames.Add(colorsInLedOrder.ToArray());
    }
}
