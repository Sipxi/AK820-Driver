using Ak820Driver.Core.Lighting;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Tests.Fakes;
using Ak820Driver.Protocol;

namespace Ak820Driver.Device.Tests.Commands;

public sealed class LiveFrameSenderTests
{
    private static readonly ResponsePolicy NoRetries = new(TimeSpan.FromMilliseconds(20), MaxRetries: 0);
    private static readonly RgbColor[] FullBoardRed = Enumerable.Repeat(new RgbColor(0xFF, 0, 0), 81).ToArray();

    [Fact]
    public async Task Answered_frame_is_sent_in_three_chunks()
    {
        var keyboard = new SimulatedKeyboard();

        var sent = await new LiveFrameSender(new CommandClient(keyboard), NoRetries).TrySendAsync(FullBoardRed, CancellationToken.None);

        Assert.True(sent);
        Assert.Equal(3, keyboard.WrittenReports.Count);
    }

    [Fact]
    public async Task Unanswered_chunk_drops_the_rest_of_the_frame_without_retrying()
    {
        var keyboard = new SimulatedKeyboard();
        keyboard.SilentOpcodes.Add((byte)Opcode.SetMusicData24G64Byte);

        var sent = await new LiveFrameSender(new CommandClient(keyboard), NoRetries).TrySendAsync(FullBoardRed, CancellationToken.None);

        Assert.False(sent);
        Assert.Single(keyboard.WrittenReports);
    }
}
