using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Keys;

namespace Ak820Driver.Device.Commands;

/// <summary>Reads and writes one key table: the keys or the Fn layer. Writes go through <see cref="KeyTableWrite"/>'s factory-reset check.</summary>
public sealed class KeyTableWriter(CommandClient client, KeyboardQueries queries, KeyLayer layer)
{
    /// <summary>
    /// The driver's timeout (1 s for <c>SET_KEY</c>, 500 ms for <c>SET_FN_KEY</c>; the longer one for both)
    /// with its default retries. Resending a chunk writes the same bytes again.
    /// </summary>
    public static ResponsePolicy WritePolicy { get; } = new(TimeSpan.FromSeconds(1), 3);

    /// <summary>The region holding this writer's table.</summary>
    public MemoryRegion Region => layer == KeyLayer.Fn ? KeyboardMemoryRegions.FnKeyMatrix : KeyboardMemoryRegions.KeyMatrix;

    /// <summary>Reads the 512-byte table.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The raw table.</returns>
    public Task<byte[]> ReadAsync(CancellationToken cancellationToken) =>
        queries.ReadRegionAsync(Region, ResponsePolicy.Default, cancellationToken);

    /// <summary>Writes a table and reads it back.</summary>
    /// <param name="currentTable">The table read just before, for the factory-reset check.</param>
    /// <param name="newTable">The table to write.</param>
    /// <param name="cancellationToken">Cancels the write between chunks.</param>
    /// <returns>The table the keyboard reports afterwards.</returns>
    public async Task<byte[]> WriteAndReadBackAsync(byte[] currentTable, byte[] newTable, CancellationToken cancellationToken)
    {
        await client.ExecuteAsync(KeyTableWrite.Request(layer, currentTable, newTable), WritePolicy, cancellationToken).ConfigureAwait(false);
        return await ReadAsync(cancellationToken).ConfigureAwait(false);
    }
}
