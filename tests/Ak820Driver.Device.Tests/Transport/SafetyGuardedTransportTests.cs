using Ak820Driver.Device.Tests.Fakes;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Device.Tests.Transport;

public sealed class SafetyGuardedTransportTests
{
    [Fact]
    public async Task Refused_report_never_reaches_the_device()
    {
        var device = new ScriptedTransport();
        var guarded = new SafetyGuardedTransport(device, new OpcodeSafetyPolicy(OpcodeAllowlists.DeviceInfoOnly));
        var otaReport = new byte[64];
        otaReport[0] = 0xAA;
        otaReport[1] = 0x80;

        await Assert.ThrowsAsync<UnsafePacketException>(() => guarded.WriteAsync(otaReport, CancellationToken.None));

        Assert.Empty(device.WrittenReports);
    }

    [Fact]
    public async Task Allowed_report_is_passed_through()
    {
        var device = new ScriptedTransport();
        var guarded = new SafetyGuardedTransport(device, new OpcodeSafetyPolicy(OpcodeAllowlists.DeviceInfoOnly));
        var deviceInfoReport = new byte[64];
        deviceInfoReport[0] = 0xAA;
        deviceInfoReport[1] = 0x10;

        await guarded.WriteAsync(deviceInfoReport, CancellationToken.None);

        Assert.Single(device.WrittenReports);
    }
}
