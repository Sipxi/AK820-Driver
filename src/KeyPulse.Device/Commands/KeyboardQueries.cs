using KeyPulse.Protocol.Commands;

namespace KeyPulse.Device.Commands;

/// <summary>Read-only queries against the keyboard.</summary>
public sealed class KeyboardQueries(CommandClient client)
{
    /// <summary>Reads <c>GET_DEVICE_INFO</c>.</summary>
    /// <param name="responsePolicy">Timeout and retries.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The decoded info and the raw payload it came from.</returns>
    public async Task<DeviceInfoReading> GetDeviceInfoAsync(ResponsePolicy responsePolicy, CancellationToken cancellationToken)
    {
        var responses = await client.ExecuteAsync(GetDeviceInfoCommand.Request, responsePolicy, cancellationToken).ConfigureAwait(false);
        var payload = responses
            .SelectMany(response => response.Payload.ToArray())
            .Take(GetDeviceInfoCommand.PayloadLength)
            .ToArray();
        return new DeviceInfoReading(GetDeviceInfoCommand.Decode(payload), payload);
    }
}
