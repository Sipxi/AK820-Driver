using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Keys;

namespace Ak820Driver.Device.Commands;

/// <summary>Reads and writes the key table (not the Fn layer). Writes go through <see cref="KeyTableWrite"/>'s factory-reset check.</summary>
public sealed class KeyTableWriter(CommandClient client, KeyboardQueries queries)
{
    /// <summary>The driver's timeout for <c>SET_KEY</c> with its default retries; resending a chunk writes the same bytes again.</summary>
    public static ResponsePolicy WritePolicy { get; } = new(TimeSpan.FromSeconds(1), 3);

    /// <summary>Reads the 512-byte key table.</summary>
    /// <param name="cancellationToken">Cancels the read.</param>
    /// <returns>The raw table.</returns>
    public Task<byte[]> ReadAsync(CancellationToken cancellationToken) =>
        queries.ReadRegionAsync(KeyboardMemoryRegions.KeyMatrix, ResponsePolicy.Default, cancellationToken);

    /// <summary>Writes a table and reads it back.</summary>
    /// <param name="currentTable">The table read just before, for the factory-reset check.</param>
    /// <param name="newTable">The table to write.</param>
    /// <param name="cancellationToken">Cancels the write between chunks.</param>
    /// <returns>The table the keyboard reports afterwards.</returns>
    public async Task<byte[]> WriteAndReadBackAsync(byte[] currentTable, byte[] newTable, CancellationToken cancellationToken)
    {
        await client.ExecuteAsync(KeyTableWrite.Request(currentTable, newTable), WritePolicy, cancellationToken).ConfigureAwait(false);
        return await ReadAsync(cancellationToken).ConfigureAwait(false);
    }
}
