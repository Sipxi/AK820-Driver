using Ak820Driver.Core.Lighting;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Tests.Fakes;
using Ak820Driver.Protocol;
using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Device.Tests.Commands;

public sealed class CommandClientConcurrencyTests
{
    [Fact]
    public async Task Frames_of_concurrent_transfers_are_never_interleaved()
    {
        var keyboard = new SimulatedKeyboard().WithMemory((byte)Opcode.GetLedEffect, new byte[LedEffectCodec.PayloadLength]);
        var client = new CommandClient(keyboard);
        var frame = Enumerable.Repeat(new RgbColor(1, 2, 3), 81).ToArray();
        var policy = new ResponsePolicy(TimeSpan.FromMilliseconds(50), 0);

        var streaming = Task.Run(async () =>
        {
            for (var index = 0; index < 50; index++)
            {
                await client.SendWithoutWaitingAsync(MusicFrame24GCommand.Request(frame), CancellationToken.None);
            }
        }, TestContext.Current.CancellationToken);
        var reading = Task.Run(async () =>
        {
            for (var index = 0; index < 20; index++)
            {
                await client.ExecuteAsync(KeyboardMemoryRegions.LedEffect.ToRequest(), policy, CancellationToken.None);
            }
        }, TestContext.Current.CancellationToken);
        await Task.WhenAll(streaming, reading);

        var opcodes = keyboard.WrittenReports.Select(report => report[1]).ToArray();
        for (var index = 0; index < opcodes.Length; index++)
        {
            if (opcodes[index] == (byte)Opcode.SetMusicData24G64Byte && (keyboard.WrittenReports[index][3] | keyboard.WrittenReports[index][4] << 8) == 0)
            {
                Assert.All(opcodes[index..(index + 3)], opcode => Assert.Equal((byte)Opcode.SetMusicData24G64Byte, opcode));
            }
        }
    }
}
