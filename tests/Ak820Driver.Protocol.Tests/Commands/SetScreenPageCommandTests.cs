using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Protocol.Tests.Commands;

public sealed class SetScreenPageCommandTests
{
    [Fact]
    public void Home_page_is_page_zero_in_a_one_byte_transfer()
    {
        var frame = Assert.Single(RequestFrameEncoder.Encode(SetScreenPageCommand.HomePage(), reportLength: 64));

        Assert.Equal(Convert.FromHexString("AA520100000001000000"), frame[..10]);
        Assert.All(frame[8..], value => Assert.Equal(0, value));
    }
}
