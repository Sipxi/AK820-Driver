using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Device.Commands;

/// <summary>Writes the lighting effect and reads it back so the caller can check what the keyboard stored.</summary>
public sealed class LedEffectWriter(CommandClient client, KeyboardQueries queries)
{
    /// <summary>Reads the active effect.</summary>
    /// <param name="responsePolicy">Timeout and retries.</param>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The effect the keyboard reports.</returns>
    public async Task<LedEffect> ReadAsync(ResponsePolicy responsePolicy, CancellationToken cancellationToken)
    {
        var payload = await queries.ReadRegionAsync(KeyboardMemoryRegions.LedEffect, responsePolicy, cancellationToken).ConfigureAwait(false);
        return LedEffectCodec.Decode(payload);
    }

    /// <summary>Sends <c>SET_LED_EFFECT</c>, then reads the effect back.</summary>
    /// <param name="effect">The effect to write.</param>
    /// <param name="responsePolicy">Timeout and retries.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The effect the keyboard reports after the write.</returns>
    public async Task<LedEffect> WriteAndReadBackAsync(LedEffect effect, ResponsePolicy responsePolicy, CancellationToken cancellationToken)
    {
        await client.ExecuteAsync(SetLedEffectCommand.Request(effect), responsePolicy, cancellationToken).ConfigureAwait(false);
        return await ReadAsync(responsePolicy, cancellationToken).ConfigureAwait(false);
    }
}
