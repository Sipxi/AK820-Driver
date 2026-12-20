using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Protocol.Tests.Framing;

public sealed class ResponseFrameTests
{
    [Fact]
    public void Response_header_and_payload_are_parsed()
    {
        byte[] report = [0x55, 0x10, 0x30, 0x34, 0x12, 0x00, 0x00, 0x00, 0xDE, 0xAD];

        Assert.True(ResponseFrame.TryParse(report, out var frame));
        Assert.Equal(0x10, frame.Opcode);
        Assert.Equal(0x30, frame.LengthOrType);
        Assert.Equal(0x1234, frame.Address);
        Assert.Equal(new byte[] { 0xDE, 0xAD }, frame.Payload.ToArray());
    }

    [Theory]
    [InlineData(new byte[] { 0xAA, 0x10, 0x30, 0, 0, 0, 1, 0 })]
    [InlineData(new byte[] { 0x55, 0x10, 0x30 })]
    [InlineData(new byte[0])]
    public void Requests_and_short_reports_are_not_responses(byte[] report)
    {
        Assert.False(ResponseFrame.TryParse(report, out _));
    }
}
