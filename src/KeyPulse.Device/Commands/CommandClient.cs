using System.Diagnostics;
using KeyPulse.Device.Transport;
using KeyPulse.Protocol.Framing;

namespace KeyPulse.Device.Commands;

/// <summary>
/// Sends a transfer frame by frame and waits for the matching 0x55 response after each one,
/// like the official driver's <c>tj</c>. Unrelated input reports are skipped.
/// </summary>
public sealed class CommandClient(IHidTransport transport)
{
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

        var responses = new List<ResponseFrame>();
        foreach (var frame in RequestFrameEncoder.Encode(request, transport.OutputReportLength))
        {
            responses.Add(await SendFrameAsync(frame, (byte)request.Opcode, responsePolicy, cancellationToken).ConfigureAwait(false));
        }

        return responses;
    }

    private async Task<ResponseFrame> SendFrameAsync(
        byte[] frame, byte opcode, ResponsePolicy responsePolicy, CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt <= responsePolicy.MaxRetries; attempt++)
        {
            await transport.WriteAsync(frame, cancellationToken).ConfigureAwait(false);
            var response = await WaitForResponseAsync(opcode, responsePolicy.Timeout, cancellationToken).ConfigureAwait(false);
            if (response is not null)
            {
                return response;
            }
        }

        throw new DeviceTimeoutException(
            $"No response to opcode 0x{opcode:X2} after {responsePolicy.MaxRetries + 1} attempt(s) of {responsePolicy.Timeout.TotalMilliseconds} ms.");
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
