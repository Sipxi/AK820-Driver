using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Device.Commands;

/// <summary>
/// Sends per-key frames over the 2.4G stream. Like the official driver, a chunk that gets no answer
/// drops the rest of the frame instead of retrying, so a slow keyboard is never flooded.
/// </summary>
public sealed class LiveFrameSender(CommandClient client, ResponsePolicy responsePolicy)
{
    /// <summary>Sends one frame.</summary>
    /// <param name="colorsInLedOrder">One color per lit LED, in the board's key-list order.</param>
    /// <param name="cancellationToken">Cancels the send.</param>
    /// <returns>Whether every chunk was answered; false means the frame was dropped.</returns>
    public async Task<bool> TrySendAsync(IReadOnlyList<RgbColor> colorsInLedOrder, CancellationToken cancellationToken)
    {
        try
        {
            await client.ExecuteAsync(MusicFrame24GCommand.Request(colorsInLedOrder), responsePolicy, cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (DeviceTimeoutException)
        {
            return false;
        }
    }
}
