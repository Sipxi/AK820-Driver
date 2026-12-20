using KeyPulse.Core.Lighting;
using KeyPulse.Device.Commands;
using KeyPulse.Device.Tests.Fakes;
using KeyPulse.Protocol;
using KeyPulse.Protocol.Commands;

namespace KeyPulse.Device.Tests.Commands;

public sealed class CustomLedDataWriterTests
{
    [Fact]
    public async Task Written_colors_are_read_back_from_the_keyboard()
    {
        var keyboard = new SimulatedKeyboard()
            .StoresWritesFor((byte)Opcode.SetCustomLedData, (byte)Opcode.GetCustomLedData, CustomLedDataCodec.Encode([]));
        var client = new CommandClient(keyboard);
        var writer = new CustomLedDataWriter(client, new KeyboardQueries(client));
        var colors = new RgbColor[CustomLedDataCodec.SlotCount];
        colors[0] = new RgbColor(0xFF, 0, 0);
        colors[106] = new RgbColor(0, 0, 0xFF);

        var readBack = await writer.WriteAndReadBackAsync(colors, TestContext.Current.CancellationToken);

        Assert.Equal(colors, readBack);
        Assert.Equal(10, keyboard.WrittenReports.Count(report => report[1] == (byte)Opcode.SetCustomLedData));
    }
}
