using Ak820Driver.Device.Logging;

namespace Ak820Driver.Device.Transport;

/// <summary>Records every report written and read to an <see cref="IPacketLog"/>.</summary>
public sealed class LoggingTransport(IHidTransport inner, IPacketLog packetLog) : IHidTransport
{
    /// <inheritdoc />
    public int OutputReportLength => inner.OutputReportLength;

    /// <inheritdoc />
    public async Task WriteAsync(ReadOnlyMemory<byte> reportPayload, CancellationToken cancellationToken)
    {
        await inner.WriteAsync(reportPayload, cancellationToken).ConfigureAwait(false);
        packetLog.Record(PacketDirection.Sent, reportPayload.Span);
    }

    /// <inheritdoc />
    public async Task<byte[]?> ReadAsync(TimeSpan timeout, CancellationToken cancellationToken)
    {
        var report = await inner.ReadAsync(timeout, cancellationToken).ConfigureAwait(false);
        if (report is not null)
        {
            packetLog.Record(PacketDirection.Received, report);
        }

        return report;
    }

    /// <inheritdoc />
    public void Dispose() => inner.Dispose();
}
