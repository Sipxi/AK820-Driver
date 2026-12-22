using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Protocol.Macros;

/// <summary>
/// The <c>SET_MACRO</c> (0x25) transfers of the official driver's macro writer (RESEARCH_NOTES §13): the
/// 400-byte index at address 0 without the last-packet flag, then all blocks from address 400 with it.
/// Every write replaces all macros.
/// </summary>
public static class MacroStorageWrite
{
    /// <summary>The transfers, in sending order.</summary>
    /// <param name="storage">The encoded macros.</param>
    /// <returns>One transfer for the index, and one for the blocks when there are any.</returns>
    public static IReadOnlyList<TransferRequest> Requests(EncodedMacroStorage storage)
    {
        ArgumentNullException.ThrowIfNull(storage);
        var index = new TransferRequest(Opcode.SetMacro, MacroStorage.IndexLength) { Payload = storage.Index, MarksLastPacket = false };
        if (storage.Blocks.Length == 0)
        {
            return [index];
        }

        var blocks = new TransferRequest(Opcode.SetMacro, storage.Blocks.Length)
        {
            Payload = storage.Blocks,
            AddressStart = MacroStorage.IndexLength,
        };
        return [index, blocks];
    }
}
