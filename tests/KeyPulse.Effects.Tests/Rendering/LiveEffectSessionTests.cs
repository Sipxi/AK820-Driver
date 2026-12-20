using System.Collections.Concurrent;
using KeyPulse.Core.Lighting;
using KeyPulse.Effects.Rendering;
using KeyPulse.Effects.Typing;

namespace KeyPulse.Effects.Tests.Rendering;

public sealed class LiveEffectSessionTests
{
    [Fact]
    public async Task A_key_press_shows_up_dark_in_the_streamed_frames()
    {
        var sink = new RecordingSink();
        var effect = new DarkOnPressEffect { Color = new RgbColor(0xFF, 0x4D, 0x00) };
        var position = TestFrames.AnsiLayout.IndexOf("A");
        using (var session = new LiveEffectSession(TestFrames.AnsiLayout, effect, sink, framesPerSecond: 60))
        {
            session.Start();
            await Task.Delay(200, TestContext.Current.CancellationToken);
            effect.OnKeyPressed(position);
            await Task.Delay(200, TestContext.Current.CancellationToken);
        }

        Assert.Contains(sink.Frames, frame => frame[position] == RgbColor.Black);
    }

    private sealed class RecordingSink : IFrameSink
    {
        public ConcurrentBag<RgbColor[]> Frames { get; } = [];

        public void Send(IReadOnlyList<RgbColor> colorsInLedOrder) => Frames.Add(colorsInLedOrder.ToArray());
    }
}
