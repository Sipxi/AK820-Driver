using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Tests.Fakes;
using Ak820Driver.Protocol;

namespace Ak820Driver.Device.Tests.Commands;

public sealed class KeyboardQueriesTests
{
    [Fact]
    public async Task Device_info_is_decoded_from_the_response_payload()
    {
        var payload = new byte[48];
        payload[6] = 0x0D;
        payload[7] = 0x88;
        payload[8] = 0x07;
        payload[9] = 0x01;
        var transport = new ScriptedTransport().ThenRead(Reports.Response((byte)Opcode.GetDeviceInfo, payload));
        var queries = new KeyboardQueries(new CommandClient(transport));

        var reading = await queries.GetDeviceInfoAsync(ResponsePolicy.Default, CancellationToken.None);

        Assert.Equal(0x880D, reading.Info.ProductId);
        Assert.Equal("1.07", reading.Info.FirmwareVersion);
        Assert.Equal(48, reading.RawPayload.Count);
    }
}
