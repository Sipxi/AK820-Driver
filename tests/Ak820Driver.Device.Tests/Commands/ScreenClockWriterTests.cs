using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Tests.Fakes;
using Ak820Driver.Protocol;

namespace Ak820Driver.Device.Tests.Commands;

public sealed class ScreenClockWriterTests
{
    private static readonly ResponsePolicy FastSingleAttempt = new(TimeSpan.FromMilliseconds(20), MaxRetries: 0);

    [Fact]
    public async Task Set_sends_one_clock_frame()
    {
        var keyboard = new SimulatedKeyboard();

        await new ScreenClockWriter(new CommandClient(keyboard)).SetAsync(new DateTime(2026, 12, 20, 12, 34, 0), FastSingleAttempt, CancellationToken.None);

        var report = Assert.Single(keyboard.WrittenReports);
        Assert.Equal((byte)Opcode.SetTemporaryCommandData, report[1]);
        Assert.Equal(Convert.FromHexString("5A015A1A0C140C2200"), report[8..17]);
    }

    [Fact]
    public async Task Set_without_an_answer_times_out_after_one_attempt()
    {
        var keyboard = new SimulatedKeyboard();
        keyboard.SilentOpcodes.Add((byte)Opcode.SetTemporaryCommandData);

        await Assert.ThrowsAsync<DeviceTimeoutException>(
            () => new ScreenClockWriter(new CommandClient(keyboard)).SetAsync(DateTime.Now, FastSingleAttempt, CancellationToken.None));
        Assert.Single(keyboard.WrittenReports);
    }
}
