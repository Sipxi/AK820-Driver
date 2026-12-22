using System.Buffers.Binary;
using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Protocol.Macros;

/// <summary>The bytes <c>SET_MACRO</c> writes: the 400-byte index, then every block from offset 400.</summary>
/// <param name="Index">One little-endian offset per slot; 0 for an empty slot.</param>
/// <param name="Blocks">The blocks, back to back; empty when no macro has steps.</param>
public sealed record EncodedMacroStorage(byte[] Index, byte[] Blocks);

/// <summary>
/// Turns macros into the storage layout of the official driver's macro writer (RESEARCH_NOTES §13): a
/// block is <c>[steps × 2 (LE16), 0, 0]</c> followed by the steps, blocks packed from offset 400 in slot
/// order, macros without steps left out.
/// </summary>
public static class MacroStorageCodec
{
    /// <summary>Space for blocks when the keyboard does not report its own (device info byte 1 = 0): the driver uses 512.</summary>
    public const int DefaultBlockSpace = 512;

    /// <summary>Encodes the macros.</summary>
    /// <param name="macros">Macros with distinct ids 0–99.</param>
    /// <param name="blockSpace">Bytes available for blocks.</param>
    /// <returns>The index and the blocks.</returns>
    /// <exception cref="ArgumentException">An id is out of range or repeated, or the blocks do not fit.</exception>
    public static EncodedMacroStorage Encode(IReadOnlyList<Macro> macros, int blockSpace = DefaultBlockSpace)
    {
        ArgumentNullException.ThrowIfNull(macros);
        if (macros.Any(macro => macro.Id is < 0 or >= MacroStorage.SlotCount) || macros.Select(macro => macro.Id).Distinct().Count() != macros.Count)
        {
            throw new ArgumentException("Macro ids must be distinct and between 0 and 99.", nameof(macros));
        }

        var stored = macros.Where(macro => macro.Actions.Count > 0).OrderBy(macro => macro.Id).ToArray();
        var needed = BlockBytes(stored);
        if (needed > blockSpace)
        {
            throw new ArgumentException($"The macros need {needed} bytes; the keyboard has {blockSpace}.", nameof(macros));
        }

        var index = new byte[MacroStorage.IndexLength];
        var blocks = new byte[needed];
        var blockPosition = 0;
        foreach (var macro in stored)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(index.AsSpan(macro.Id * 4), (uint)(MacroStorage.IndexLength + blockPosition));
            BinaryPrimitives.WriteUInt16LittleEndian(blocks.AsSpan(blockPosition), (ushort)(macro.Actions.Count * 2));
            for (var step = 0; step < macro.Actions.Count; step++)
            {
                macro.Actions[step].Encode(blocks.AsSpan(blockPosition + MacroStorage.HeaderLength + step * MacroAction.Length, MacroAction.Length));
            }

            blockPosition += MacroStorage.HeaderLength + macro.Actions.Count * MacroAction.Length;
        }

        return new EncodedMacroStorage(index, blocks);
    }

    /// <summary>Bytes the macros take in block space.</summary>
    /// <param name="macros">The macros.</param>
    /// <returns>Headers plus steps of every macro with steps.</returns>
    public static int BlockBytes(IEnumerable<Macro> macros) =>
        macros.Where(macro => macro.Actions.Count > 0).Sum(macro => MacroStorage.HeaderLength + macro.Actions.Count * MacroAction.Length);

    /// <summary>Decodes the steps after a block header.</summary>
    /// <param name="actions">Step bytes, four per step.</param>
    /// <returns>The steps.</returns>
    public static IReadOnlyList<MacroAction> DecodeActions(ReadOnlySpan<byte> actions)
    {
        var steps = new MacroAction[actions.Length / MacroAction.Length];
        for (var step = 0; step < steps.Length; step++)
        {
            steps[step] = MacroAction.Decode(actions.Slice(step * MacroAction.Length, MacroAction.Length));
        }

        return steps;
    }
}
