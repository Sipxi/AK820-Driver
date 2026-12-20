using Ak820Driver.Core.Lighting;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Tests.Fakes;
using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Device.Tests.Commands;

public sealed class UnacknowledgedSendTests
{
    [Fact]
    public async Task All_chunks_are_written_before_any_answer_is_read()
    {
        var keyboard = new SimulatedKeyboard();
        var client = new CommandClient(keyboard);
        var colors = Enumerable.Repeat(new RgbColor(0xFF, 0, 0), 81).ToArray();

        await client.SendWithoutWaitingAsync(MusicFrame24GCommand.Request(colors), CancellationToken.None);

        Assert.Equal([0, 56, 112], keyboard.WrittenReports.Select(report => report[3] | report[4] << 8));
    }

    [Fact]
    public async Task Collect_returns_the_answers_that_arrive()
    {
        var keyboard = new SimulatedKeyboard();
        var client = new CommandClient(keyboard);
        await client.SendWithoutWaitingAsync(MusicFrame24GCommand.Request([new RgbColor(1, 2, 3)]), CancellationToken.None);

        var responses = await client.CollectResponsesAsync(TimeSpan.FromMilliseconds(50), CancellationToken.None);

        Assert.Equal(0x3C, Assert.Single(responses).Opcode);
    }
}
