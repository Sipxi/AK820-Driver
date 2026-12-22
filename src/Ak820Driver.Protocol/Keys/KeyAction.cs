namespace Ak820Driver.Protocol.Keys;

/// <summary>
/// One 4-byte key slot of <c>GET_KEY</c> / <c>GET_FN_KEY</c> (RESEARCH_NOTES §13): the action type and its
/// three parameters. A table holds <see cref="SlotCount"/> slots; slot N belongs to the key whose LED index
/// (the driver's key <c>value</c>) is N.
/// </summary>
/// <param name="PageType">Action type; values of 128 and up are the newer function format.</param>
/// <param name="Param1">First parameter.</param>
/// <param name="Param2">Second parameter.</param>
/// <param name="Param3">Third parameter.</param>
public readonly record struct KeyAction(byte PageType, byte Param1, byte Param2, byte Param3)
{
    /// <summary>Slots in a key table.</summary>
    public const int SlotCount = 128;

    /// <summary>Bytes per slot.</summary>
    public const int SlotLength = 4;

    /// <summary>Length of a whole table.</summary>
    public const int TableLength = SlotCount * SlotLength;

    /// <summary>Lowest page type of the newer function format.</summary>
    public const byte FunctionV2Flag = 0x80;

    /// <summary>The action type, when it is one of the known ones below 128.</summary>
    public KeyActionPage? Page => PageType < FunctionV2Flag && Enum.IsDefined((KeyActionPage)PageType) ? (KeyActionPage)PageType : null;

    /// <summary>The number of a firmware function (page 13).</summary>
    public int FunctionNumber => Param1 << 16 | Param2 << 8 | Param3;

    /// <summary>The consumer usage of a media key (page 3).</summary>
    public int ConsumerUsage => Param1 | Param2 << 8;

    /// <summary>A plain keyboard key.</summary>
    /// <param name="hidUsage">HID keyboard usage, 1–255.</param>
    /// <param name="modifiers">Modifier bits held with it (1 L-Ctrl, 2 L-Shift, 4 L-Alt, 8 L-Win, 16–128 the right ones).</param>
    /// <returns>The action.</returns>
    public static KeyAction Keyboard(int hidUsage, byte modifiers = 0)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(hidUsage, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(hidUsage, byte.MaxValue);
        return new KeyAction((byte)KeyActionPage.Keyboard, modifiers, (byte)hidUsage, 0);
    }

    /// <summary>A copy of a table with one slot replaced.</summary>
    /// <param name="table">A whole table.</param>
    /// <param name="slot">The slot, 0–127.</param>
    /// <param name="action">The new action.</param>
    /// <returns>The new table; the given one is left alone.</returns>
    public static byte[] WithSlot(ReadOnlySpan<byte> table, int slot, KeyAction action)
    {
        if (table.Length != TableLength)
        {
            throw new ArgumentException($"A key table has {TableLength} bytes, got {table.Length}.", nameof(table));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(slot);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(slot, SlotCount);
        var copy = table.ToArray();
        var offset = slot * SlotLength;
        copy[offset] = action.PageType;
        copy[offset + 1] = action.Param1;
        copy[offset + 2] = action.Param2;
        copy[offset + 3] = action.Param3;
        return copy;
    }

    /// <summary>Reads a whole table.</summary>
    /// <param name="table">At least <see cref="TableLength"/> bytes.</param>
    /// <returns><see cref="SlotCount"/> actions, indexed by slot.</returns>
    public static KeyAction[] ParseTable(ReadOnlySpan<byte> table)
    {
        if (table.Length < TableLength)
        {
            throw new ArgumentException($"A key table needs {TableLength} bytes, got {table.Length}.", nameof(table));
        }

        var actions = new KeyAction[SlotCount];
        for (var slot = 0; slot < SlotCount; slot++)
        {
            var offset = slot * SlotLength;
            actions[slot] = new KeyAction(table[offset], table[offset + 1], table[offset + 2], table[offset + 3]);
        }

        return actions;
    }
}
