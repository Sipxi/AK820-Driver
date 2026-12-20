using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Device.Transport;

/// <summary>
/// Runs every outgoing report through an <see cref="OpcodeSafetyPolicy"/> before it reaches the
/// inner transport. A refused report throws and is never written.
/// </summary>
public sealed class SafetyGuardedTransport(IHidTransport inner, OpcodeSafetyPolicy policy) : IHidTransport
{
    /// <inheritdoc />
    public int OutputReportLength => inner.OutputReportLength;

    /// <inheritdoc />
    /// <exception cref="UnsafePacketException">The policy refuses the report.</exception>
    public Task WriteAsync(ReadOnlyMemory<byte> reportPayload, CancellationToken cancellationToken)
    {
        policy.EnsureAllowed(reportPayload.Span);
        return inner.WriteAsync(reportPayload, cancellationToken);
    }

    /// <inheritdoc />
    public Task<byte[]?> ReadAsync(TimeSpan timeout, CancellationToken cancellationToken) =>
        inner.ReadAsync(timeout, cancellationToken);

    /// <inheritdoc />
    public void Dispose() => inner.Dispose();
}
