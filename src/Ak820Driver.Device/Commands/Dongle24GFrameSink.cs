using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Device.Commands;

/// <summary>
/// Sends frames over the 2.4G per-key stream (0x3C). The keyboard never answers these packets, so
/// chunks are written back to back; the HID write itself is the only back-pressure.
/// </summary>
public sealed class Dongle24GFrameSink(CommandClient client) : IFrameSink
{
    /// <inheritdoc />
    public void Send(IReadOnlyList<RgbColor> colorsInLedOrder) =>
        client.SendWithoutWaitingAsync(MusicFrame24GCommand.Request(colorsInLedOrder), CancellationToken.None).GetAwaiter().GetResult();
}
