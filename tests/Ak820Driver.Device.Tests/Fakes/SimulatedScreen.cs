using Ak820Driver.Device.Transport;

namespace Ak820Driver.Device.Tests.Fakes;

/// <summary>The wired 0xFF67 screen collection: answers every report with opcode 0x41, like the keyboard.</summary>
internal sealed class SimulatedScreen(int outputReportLength) : IHidTransport
{
    private const byte AcknowledgementOpcode = 0x41;
    private bool hasPendingAnswer;

    public List<byte[]> WrittenReports { get; } = [];

    public int OutputReportLength => outputReportLength;

    public Task WriteAsync(ReadOnlyMemory<byte> reportPayload, CancellationToken cancellationToken)
    {
        WrittenReports.Add(reportPayload.ToArray());
        hasPendingAnswer = true;
        return Task.CompletedTask;
    }

    public Task<byte[]?> ReadAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        var answer = hasPendingAnswer ? Reports.Response(AcknowledgementOpcode) : null;
        hasPendingAnswer = false;
        return Task.FromResult(answer);
    }

    public void Dispose()
    {
    }
}
