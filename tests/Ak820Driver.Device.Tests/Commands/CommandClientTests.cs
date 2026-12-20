using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Tests.Fakes;
using Ak820Driver.Protocol;
using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Device.Tests.Commands;

public sealed class CommandClientTests
{
    private const byte DeviceInfoOpcode = (byte)Opcode.GetDeviceInfo;
    private static readonly ResponsePolicy FastPolicy = new(TimeSpan.FromMilliseconds(50), MaxRetries: 2);

    [Fact]
    public async Task Sends_the_encoded_frame_and_returns_the_matching_response()
    {
        var transport = new ScriptedTransport().ThenRead(Reports.Response(DeviceInfoOpcode, 0x01, 0x02));

        var responses = await new CommandClient(transport).ExecuteAsync(GetDeviceInfoCommand.Request, FastPolicy, CancellationToken.None);

        var written = Assert.Single(transport.WrittenReports);
        Assert.Equal(RequestFrameEncoder.Encode(GetDeviceInfoCommand.Request, 64)[0], written);
        Assert.Equal(new byte[] { 0x01, 0x02 }, Assert.Single(responses).Payload[..2].ToArray());
    }

    [Fact]
    public async Task Skips_notifications_and_responses_to_other_opcodes()
    {
        var transport = new ScriptedTransport()
            .ThenRead(Reports.Response(0xFA))
            .ThenRead(0x01, 0x02, 0x03)
            .ThenRead(Reports.Response(DeviceInfoOpcode, 0x42));

        var responses = await new CommandClient(transport).ExecuteAsync(GetDeviceInfoCommand.Request, FastPolicy, CancellationToken.None);

        Assert.Single(transport.WrittenReports);
        Assert.Equal(0x42, responses[0].Payload.Span[0]);
    }

    [Fact]
    public async Task Resends_after_a_timeout()
    {
        var transport = new ScriptedTransport().ThenTimeOut().ThenRead(Reports.Response(DeviceInfoOpcode));

        await new CommandClient(transport).ExecuteAsync(GetDeviceInfoCommand.Request, FastPolicy, CancellationToken.None);

        Assert.Equal(2, transport.WrittenReports.Count);
    }

    [Fact]
    public async Task Gives_up_after_the_configured_retries()
    {
        var transport = new ScriptedTransport();

        await Assert.ThrowsAsync<DeviceTimeoutException>(
            () => new CommandClient(transport).ExecuteAsync(GetDeviceInfoCommand.Request, FastPolicy, CancellationToken.None));

        Assert.Equal(FastPolicy.MaxRetries + 1, transport.WrittenReports.Count);
    }

    [Fact]
    public async Task Waits_for_a_response_after_every_chunk()
    {
        var request = new TransferRequest(Opcode.GetCustomLedData, 120);
        var opcode = (byte)Opcode.GetCustomLedData;
        var transport = new ScriptedTransport()
            .ThenRead(Reports.Response(opcode))
            .ThenRead(Reports.Response(opcode))
            .ThenRead(Reports.Response(opcode));

        var responses = await new CommandClient(transport).ExecuteAsync(request, FastPolicy, CancellationToken.None);

        Assert.Equal(3, transport.WrittenReports.Count);
        Assert.Equal(3, responses.Count);
    }
}
