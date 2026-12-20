using System.Diagnostics;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Device.Commands;

/// <summary>
/// Sends a transfer frame by frame and waits for the matching 0x55 response after each one,
/// like the official driver's <c>tj</c>. Unrelated input reports are skipped. Transfers from different
/// threads (live frames and setting changes) run one at a time, never interleaved.
/// </summary>
public sealed class CommandClient(IHidTransport transport)
{
    private readonly SemaphoreSlim transferGate = new(1, 1);

    /// <summary>Executes a transfer.</summary>
    /// <param name="request">The transfer to send.</param>
    /// <param name="responsePolicy">Timeout and retries per frame.</param>
    /// <param name="cancellationToken">Cancels the transfer.</param>
    /// <returns>One response per frame, in order.</returns>
    /// <exception cref="DeviceTimeoutException">A frame got no response after all retries.</exception>
    public async Task<IReadOnlyList<ResponseFrame>> ExecuteAsync(
        TransferRequest request, ResponsePolicy responsePolicy, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentNullException.ThrowIfNull(responsePolicy);

        await transferGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var responses = new List<ResponseFrame>();
            foreach (var frame in RequestFrameEncoder.Encode(request, transport.OutputReportLength))
            {
                responses.Add(await SendFrameAsync(frame, (byte)request.Opcode, responsePolicy, cancellationToken).ConfigureAwait(false));
            }

            return responses;
        }
        finally
        {
            transferGate.Release();
        }
    }

    /// <summary>
    /// Sends ready-made reports one by one and waits after each for a response with the given opcode,
    /// for transfers with their own header layout such as the screen upload.
    /// </summary>
    /// <param name="reports">The reports, each of the transport's output length.</param>
    /// <param name="responseOpcode">Opcode of the expected answers.</param>
    /// <param name="responsePolicy">Timeout and retries per report.</param>
    /// <param name="progress">Receives the number of reports answered so far.</param>
    /// <param name="cancellationToken">Cancels the transfer between reports.</param>
    /// <exception cref="DeviceTimeoutException">A report got no answer; the rest are not sent.</exception>
    public async Task SendReportsAsync(
        IReadOnlyList<byte[]> reports, byte responseOpcode, ResponsePolicy responsePolicy, IProgress<int>? progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(reports);
        ArgumentNullException.ThrowIfNull(responsePolicy);
        await transferGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            for (var reportIndex = 0; reportIndex < reports.Count; reportIndex++)
            {
                await SendFrameAsync(reports[reportIndex], responseOpcode, responsePolicy, cancellationToken).ConfigureAwait(false);
                progress?.Report(reportIndex + 1);
            }
        }
        finally
        {
            transferGate.Release();
        }
    }

    /// <summary>
    /// Writes every frame of a transfer back to back without waiting for answers. Use only for
    /// streaming opcodes; read the answers afterwards with <see cref="CollectResponsesAsync"/>.
    /// </summary>
    /// <param name="request">The transfer to send.</param>
    /// <param name="cancellationToken">Cancels the transfer.</param>
    public async Task SendWithoutWaitingAsync(TransferRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        await transferGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            foreach (var frame in RequestFrameEncoder.Encode(request, transport.OutputReportLength))
            {
                await transport.WriteAsync(frame, cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            transferGate.Release();
        }
    }

    /// <summary>Reads every response frame that arrives within the window.</summary>
    /// <param name="window">How long to listen.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The responses in arrival order; other input reports are skipped.</returns>
    public async Task<IReadOnlyList<ResponseFrame>> CollectResponsesAsync(TimeSpan window, CancellationToken cancellationToken)
    {
        var responses = new List<ResponseFrame>();
        var elapsed = Stopwatch.StartNew();
        while (elapsed.Elapsed < window)
        {
            var report = await transport.ReadAsync(window - elapsed.Elapsed, cancellationToken).ConfigureAwait(false);
            if (report is null)
            {
                break;
            }

            if (ResponseFrame.TryParse(report, out var response))
            {
                responses.Add(response);
            }
        }

        return responses;
    }

    private async Task<ResponseFrame> SendFrameAsync(
        byte[] frame, byte responseOpcode, ResponsePolicy responsePolicy, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt <= responsePolicy.MaxRetries; attempt++)
        {
            await transport.WriteAsync(frame, cancellationToken).ConfigureAwait(false);
            var response = await WaitForResponseAsync(responseOpcode, responsePolicy.Timeout, cancellationToken).ConfigureAwait(false);
            if (response is not null)
            {
                return response;
            }
        }

        throw new DeviceTimeoutException(
            $"No response with opcode 0x{responseOpcode:X2} after {responsePolicy.MaxRetries + 1} attempt(s) of {responsePolicy.Timeout.TotalMilliseconds} ms.");
    }

    private async Task<ResponseFrame?> WaitForResponseAsync(byte opcode, TimeSpan timeout, CancellationToken cancellationToken)
    {
        var elapsed = Stopwatch.StartNew();
        while (elapsed.Elapsed < timeout)
        {
            var report = await transport.ReadAsync(timeout - elapsed.Elapsed, cancellationToken).ConfigureAwait(false);
            if (report is null)
            {
                return null;
            }

            if (ResponseFrame.TryParse(report, out var response) && response.Opcode == opcode)
            {
                return response;
            }
        }

        return null;
    }
}
