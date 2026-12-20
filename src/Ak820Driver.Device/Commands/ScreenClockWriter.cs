using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Device.Commands;

/// <summary>Sets the clock shown on the keyboard screen. Verified over the 2.4G dongle (PROTOCOL_VERIFIED.md).</summary>
public sealed class ScreenClockWriter(CommandClient client)
{
    /// <summary>One attempt with the driver's usual timeout: the clock is not worth retrying at once.</summary>
    public static ResponsePolicy SingleAttempt { get; } = ResponsePolicy.Default with { MaxRetries = 0 };

    /// <summary>Sends the time; the keyboard answers by echoing it.</summary>
    /// <param name="localTime">The time to show.</param>
    /// <param name="responsePolicy">Timeout and retries.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <exception cref="DeviceTimeoutException">The keyboard did not answer.</exception>
    public Task SetAsync(DateTime localTime, ResponsePolicy responsePolicy, CancellationToken cancellationToken) =>
        client.ExecuteAsync(SetScreenClockCommand.Request(localTime), responsePolicy, cancellationToken);
}
