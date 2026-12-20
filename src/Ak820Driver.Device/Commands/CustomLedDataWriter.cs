using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Device.Commands;

/// <summary>Reads and writes the per-key colors of lighting mode 128, checking each write by reading it back.</summary>
public sealed class CustomLedDataWriter(CommandClient client, KeyboardQueries queries)
{
    /// <summary>The official driver's timeout for this write: 2 s per frame.</summary>
    private static readonly ResponsePolicy WritePolicy = new(TimeSpan.FromSeconds(2), 3);

    /// <summary>Reads the stored per-key colors.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>Colors indexed by LED index.</returns>
    public async Task<RgbColor[]> ReadAsync(CancellationToken cancellationToken)
    {
        var payload = await queries.ReadRegionAsync(KeyboardMemoryRegions.CustomLedData, ResponsePolicy.Default, cancellationToken)
            .ConfigureAwait(false);
        return CustomLedDataCodec.Decode(payload);
    }

    /// <summary>Writes per-key colors, then reads them back.</summary>
    /// <param name="colorsByLedIndex">Colors indexed by LED index.</param>
    /// <param name="cancellationToken">Cancels the write.</param>
    /// <returns>The colors the keyboard reports after the write.</returns>
    public async Task<RgbColor[]> WriteAndReadBackAsync(IReadOnlyList<RgbColor> colorsByLedIndex, CancellationToken cancellationToken)
    {
        await client.ExecuteAsync(CustomLedDataCodec.WriteRequest(colorsByLedIndex), WritePolicy, cancellationToken).ConfigureAwait(false);
        return await ReadAsync(cancellationToken).ConfigureAwait(false);
    }
}
