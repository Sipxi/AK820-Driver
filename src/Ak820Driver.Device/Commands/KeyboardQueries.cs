using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Device.Commands;

/// <summary>Read-only queries against the keyboard.</summary>
public sealed class KeyboardQueries(CommandClient client)
{
    /// <summary>Reads <c>GET_DEVICE_INFO</c>.</summary>
    /// <param name="responsePolicy">Timeout and retries.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The decoded info and the raw payload it came from.</returns>
    public async Task<DeviceInfoReading> GetDeviceInfoAsync(ResponsePolicy responsePolicy, CancellationToken cancellationToken)
    {
        var region = new MemoryRegion("device-info", GetDeviceInfoCommand.Request.Opcode, GetDeviceInfoCommand.PayloadLength);
        var payload = await ReadRegionAsync(region, responsePolicy, cancellationToken).ConfigureAwait(false);
        return new DeviceInfoReading(GetDeviceInfoCommand.Decode(payload), payload);
    }

    /// <summary>Reads a region: sends the GET transfer and joins the response payloads.</summary>
    /// <param name="region">What to read.</param>
    /// <param name="responsePolicy">Timeout and retries.</param>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>Exactly <see cref="MemoryRegion.Length"/> bytes.</returns>
    public async Task<byte[]> ReadRegionAsync(MemoryRegion region, ResponsePolicy responsePolicy, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(region);
        var responses = await client.ExecuteAsync(region.ToRequest(), responsePolicy, cancellationToken).ConfigureAwait(false);
        var payload = responses.SelectMany(response => response.Payload.ToArray()).Take(region.Length).ToArray();
        if (payload.Length < region.Length)
        {
            throw new InvalidDataException($"Region {region.Name}: expected {region.Length} bytes, got {payload.Length}.");
        }

        return payload;
    }
}
