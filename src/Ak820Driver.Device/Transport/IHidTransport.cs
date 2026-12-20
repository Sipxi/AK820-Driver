namespace Ak820Driver.Device.Transport;

/// <summary>
/// Raw report I/O with one HID collection. Payloads never include the report ID byte.
/// Replaceable by a fake in tests and dry runs.
/// </summary>
public interface IHidTransport : IDisposable
{
    /// <summary>Length of one output report payload, without the report ID byte.</summary>
    int OutputReportLength { get; }

    /// <summary>Writes one output report.</summary>
    /// <param name="reportPayload">Exactly <see cref="OutputReportLength"/> bytes.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>A task that completes when the report has been written.</returns>
    Task WriteAsync(ReadOnlyMemory<byte> reportPayload, CancellationToken cancellationToken);

    /// <summary>Reads the next input report.</summary>
    /// <param name="timeout">How long to wait.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The report payload, or <c>null</c> if nothing arrived in time.</returns>
    Task<byte[]?> ReadAsync(TimeSpan timeout, CancellationToken cancellationToken);
}
