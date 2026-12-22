using Ak820Driver.Core.Lighting;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Tests.Fakes;

namespace Ak820Driver.Device.Tests.Commands;

public sealed class UsbFrameSinkTests
{
    private const byte UsbStreamOpcode = 0x32;

    private static readonly int[] TwentyKeys = Enumerable.Range(0, 20).ToArray();
    private static readonly RgbColor[] TwentyRedKeys = Enumerable.Repeat(new RgbColor(255, 0, 0), 20).ToArray();

    [Fact]
    public void A_frame_goes_out_as_answered_0x32_chunks_with_led_indices()
    {
        var keyboard = new SimulatedKeyboard();
        var sink = new UsbFrameSink(new CommandClient(keyboard), TwentyKeys, new ManualTimeProvider());

        sink.Send(TwentyRedKeys);

        Assert.Equal(2, keyboard.WrittenReports.Count);
        Assert.All(keyboard.WrittenReports, report => Assert.Equal(UsbStreamOpcode, report[1]));
        Assert.Equal(new byte[] { 0, 255, 0, 0, 1, 255, 0, 0 }, keyboard.WrittenReports[0][8..16]);
        Assert.Equal(0, sink.SkippedFrames);
    }

    [Fact]
    public void An_unanswered_frame_is_skipped_without_resending()
    {
        var keyboard = new SimulatedKeyboard();
        keyboard.SilentOpcodes.Add(UsbStreamOpcode);
        var sink = new UsbFrameSink(new CommandClient(keyboard), TwentyKeys, new ManualTimeProvider());

        sink.Send(TwentyRedKeys);

        Assert.Single(keyboard.WrittenReports);
        Assert.Equal(1, sink.SkippedFrames);
    }

    [Fact]
    public void Quiet_shorter_than_the_limit_is_tolerated_and_an_answer_resets_it()
    {
        var keyboard = new SimulatedKeyboard();
        var clock = new ManualTimeProvider();
        var sink = new UsbFrameSink(new CommandClient(keyboard), TwentyKeys, clock);
        keyboard.SilentOpcodes.Add(UsbStreamOpcode);
        sink.Send(TwentyRedKeys);
        clock.Advance(TimeSpan.FromSeconds(1.5));
        sink.Send(TwentyRedKeys);

        keyboard.SilentOpcodes.Clear();
        sink.Send(TwentyRedKeys);
        keyboard.SilentOpcodes.Add(UsbStreamOpcode);
        clock.Advance(TimeSpan.FromSeconds(1.5));
        sink.Send(TwentyRedKeys);

        Assert.Equal(3, sink.SkippedFrames);
    }

    [Fact]
    public void Quiet_longer_than_the_limit_fails_the_stream()
    {
        var keyboard = new SimulatedKeyboard();
        keyboard.SilentOpcodes.Add(UsbStreamOpcode);
        var clock = new ManualTimeProvider();
        var sink = new UsbFrameSink(new CommandClient(keyboard), TwentyKeys, clock);
        sink.Send(TwentyRedKeys);
        clock.Advance(UsbFrameSink.MaxSilence + TimeSpan.FromMilliseconds(100));

        Assert.Throws<DeviceTimeoutException>(() => sink.Send(TwentyRedKeys));
    }
}
