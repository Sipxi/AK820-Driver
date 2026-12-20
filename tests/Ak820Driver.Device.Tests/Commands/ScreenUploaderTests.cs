using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Tests.Fakes;
using Ak820Driver.Protocol.Screen;

namespace Ak820Driver.Device.Tests.Commands;

public sealed class ScreenUploaderTests
{
    private const byte UploadOpcode = 0x50;
    private const byte AcknowledgementOpcode = 0x41;

    [Fact]
    public async Task Each_report_waits_for_an_acknowledgement_with_opcode_0x41()
    {
        var transport = new ScriptedTransport();
        var reports = ScreenUploadFrames.Encode(new byte[100], reportLength: 64);
        foreach (var _ in reports)
        {
            transport.ThenRead(Reports.Response(UploadOpcode)).ThenRead(Reports.Response(AcknowledgementOpcode));
        }

        var answered = new List<int>();
        await new CommandClient(transport).SendReportsAsync(
            reports, AcknowledgementOpcode, ScreenUploader.UploadPolicy, new SynchronousProgress(answered.Add), CancellationToken.None);

        Assert.Equal(2, transport.WrittenReports.Count);
        Assert.Equal([1, 2], answered);
    }

    [Fact]
    public async Task A_missing_acknowledgement_stops_the_upload_without_resending()
    {
        var transport = new ScriptedTransport().ThenTimeOut();
        var reports = ScreenUploadFrames.Encode(new byte[100], reportLength: 64);

        await Assert.ThrowsAsync<DeviceTimeoutException>(() => new CommandClient(transport).SendReportsAsync(
            reports, AcknowledgementOpcode, ScreenUploader.UploadPolicy, null, CancellationToken.None));

        Assert.Single(transport.WrittenReports);
    }

    private sealed class SynchronousProgress(Action<int> report) : IProgress<int>
    {
        public void Report(int value) => report(value);
    }
}
