using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Protocol.Tests.Commands;

public sealed class SetScreenClockCommandTests
{
    [Fact]
    public void Request_is_a_single_frame_with_the_time_and_weekday()
    {
        var sunday = new DateTime(2026, 12, 20, 23, 59, 58);

        var frame = Assert.Single(RequestFrameEncoder.Encode(SetScreenClockCommand.Request(sunday), reportLength: 64));

        Assert.Equal(Convert.FromHexString("AA34180000000100"), frame[..8]);
        Assert.Equal(Convert.FromHexString("5A015A1A0C14173B3A00"), frame[8..18]);
        Assert.All(frame[18..], value => Assert.Equal(0, value));
    }

    [Fact]
    public void Saturday_is_weekday_six()
    {
        var request = SetScreenClockCommand.Request(new DateTime(2026, 12, 19));

        Assert.Equal(6, request.Payload.Span[9]);
    }
}
