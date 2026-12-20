using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Tests.Fakes;
using Ak820Driver.Protocol;
using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Device.Tests.Commands;

public sealed class LedEffectWriterTests
{
    private static readonly ResponsePolicy FastPolicy = new(TimeSpan.FromMilliseconds(20), MaxRetries: 1);

    [Fact]
    public async Task Write_sends_one_frame_and_returns_the_effect_read_back()
    {
        var keyboard = new SimulatedKeyboard()
            .StoresWritesFor((byte)Opcode.SetLedEffect, (byte)Opcode.GetLedEffect, new byte[LedEffectCodec.PayloadLength]);
        var wanted = LedEffectCodec.Decode(Convert.FromHexString("01FF000000000000000603000000" + "0000"));

        var readBack = await WriterFor(keyboard).WriteAndReadBackAsync(wanted, FastPolicy, CancellationToken.None);

        Assert.Equal(wanted.WithoutStorageMarkers(), readBack.WithoutStorageMarkers());
        Assert.Equal([(byte)Opcode.SetLedEffect, (byte)Opcode.GetLedEffect], keyboard.WrittenReports.Select(report => report[1]));
    }

    [Fact]
    public async Task Write_without_an_answer_times_out()
    {
        var keyboard = new SimulatedKeyboard();
        keyboard.SilentOpcodes.Add((byte)Opcode.SetLedEffect);
        var effect = LedEffectCodec.Decode(new byte[LedEffectCodec.PayloadLength]);

        await Assert.ThrowsAsync<DeviceTimeoutException>(
            () => WriterFor(keyboard).WriteAndReadBackAsync(effect, FastPolicy, CancellationToken.None));
    }

    private static LedEffectWriter WriterFor(SimulatedKeyboard keyboard)
    {
        var client = new CommandClient(keyboard);
        return new LedEffectWriter(client, new KeyboardQueries(client));
    }
}
