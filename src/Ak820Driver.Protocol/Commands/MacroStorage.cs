using System.Buffers.Binary;

namespace Ak820Driver.Protocol.Commands;

/// <summary>
/// Layout of macro storage: a 400-byte index of slot offsets, then per-macro blocks of a 4-byte
/// header followed by 4-byte actions (ak820pro-modder PROTOCOL.md, GET_MACRO).
/// </summary>
public static class MacroStorage
{
    /// <summary>Number of macro slots.</summary>
    public const int SlotCount = 100;

    /// <summary>Length of the index region.</summary>
    public const int IndexLength = SlotCount * OffsetLength;

    /// <summary>Length of a macro block header.</summary>
    public const int HeaderLength = 4;

    /// <summary>Length of one macro action.</summary>
    public const int ActionLength = 4;

    private const int OffsetLength = 4;

    /// <summary>Returns the occupied slots and where their blocks start.</summary>
    /// <param name="index">The 400-byte index.</param>
    /// <returns>Slot ID and block offset for every non-empty slot.</returns>
    public static IReadOnlyList<MacroSlot> ParseIndex(ReadOnlySpan<byte> index)
    {
        if (index.Length < IndexLength)
        {
            throw new ArgumentException($"Macro index needs {IndexLength} bytes, got {index.Length}.", nameof(index));
        }

        var slots = new List<MacroSlot>();
        for (var slotId = 0; slotId < SlotCount; slotId++)
        {
            var blockOffset = BinaryPrimitives.ReadUInt32LittleEndian(index[(slotId * OffsetLength)..]);
            if (blockOffset != 0)
            {
                slots.Add(new MacroSlot(slotId, blockOffset));
            }
        }

        return slots;
    }

    /// <summary>Reads the action count from a block header. The device stores it doubled.</summary>
    /// <param name="header">The 4-byte block header.</param>
    /// <returns>Number of actions in the block.</returns>
    public static int ReadActionCount(ReadOnlySpan<byte> header) =>
        BinaryPrimitives.ReadUInt16LittleEndian(header) / 2;
}
