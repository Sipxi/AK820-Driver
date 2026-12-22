using Ak820Driver.Protocol.Macros;

namespace Ak820Driver.Device.Commands;

/// <summary>Writes all macros at once and reads them back.</summary>
public sealed class MacroWriter(CommandClient client, KeyboardQueries queries)
{
    /// <summary>The driver's 500 ms with its default retries; resending a chunk writes the same bytes again.</summary>
    public static ResponsePolicy WritePolicy { get; } = new(TimeSpan.FromMilliseconds(500), 3);

    /// <summary>Replaces every stored macro with the given ones.</summary>
    /// <param name="macros">All macros the keyboard should hold afterwards.</param>
    /// <param name="cancellationToken">Cancels between chunks.</param>
    /// <returns>The macros the keyboard reports afterwards.</returns>
    public async Task<IReadOnlyList<Macro>> WriteAndReadBackAsync(IReadOnlyList<Macro> macros, CancellationToken cancellationToken)
    {
        foreach (var request in MacroStorageWrite.Requests(MacroStorageCodec.Encode(macros)))
        {
            await client.ExecuteAsync(request, WritePolicy, cancellationToken).ConfigureAwait(false);
        }

        return await new MacroReader(queries).ReadAsync(cancellationToken).ConfigureAwait(false);
    }
}
