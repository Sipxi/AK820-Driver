using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Protocol.Tests.Commands;

public sealed class SetScreenSystemInfoCommandTests
{
    [Fact]
    public void Request_puts_the_marker_at_byte_6_and_the_values_from_byte_12()
    {
        var info = new ScreenSystemInfo(42, 55, 17, 48, 21, 25, 12, 3, 63);

        var frame = Assert.Single(RequestFrameEncoder.Encode(SetScreenSystemInfoCommand.Request(info), reportLength: 64));

        Assert.Equal(Convert.FromHexString("AA34180000000100"), frame[..8]);
        Assert.Equal(Convert.FromHexString("0000000000005A0000000000" + "2A37113015190C033F" + "000000"), frame[8..32]);
        Assert.All(frame[32..], value => Assert.Equal(0, value));
    }

    [Fact]
    public void Below_zero_temperatures_are_sent_as_signed_bytes()
    {
        var payload = SetScreenSystemInfoCommand.Request(new ScreenSystemInfo(0, 0, 0, 0, -5, 0, -12, 0, 0)).Payload.Span;

        Assert.Equal(0xFB, payload[16]);
        Assert.Equal(0xF4, payload[18]);
    }

    [Fact]
    public void Values_outside_the_drivers_ranges_are_clamped()
    {
        var payload = SetScreenSystemInfoCommand.Request(new ScreenSystemInfo(150, 200, -3, -200, 0, 0, 0, 40, 101)).Payload.Span;

        Assert.Equal(100, payload[12]);
        Assert.Equal(127, payload[13]);
        Assert.Equal(0, payload[14]);
        Assert.Equal(0x81, payload[15]);
        Assert.Equal(23, payload[19]);
        Assert.Equal(100, payload[20]);
    }
}
