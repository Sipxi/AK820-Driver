using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Protocol.Keys;

/// <summary>
/// Builds <c>SET_KEY</c> (0x22) or <c>SET_FN_KEY</c> (0x26): a whole 512-byte table, as the official driver always writes it
/// (RESEARCH_NOTES §13). A table is refused when it puts the factory-reset function on a slot that did
/// not hold it before.
/// </summary>
public static class KeyTableWrite
{
    /// <summary>The transfer that writes a table.</summary>
    /// <param name="layer">The key table or the Fn layer.</param>
    /// <param name="currentTable">The table as read from the keyboard just before.</param>
    /// <param name="newTable">The table to write.</param>
    /// <returns>The transfer request.</returns>
    /// <exception cref="ArgumentException">A table has the wrong length.</exception>
    /// <exception cref="InvalidOperationException">The new table adds the factory-reset function.</exception>
    public static TransferRequest Request(KeyLayer layer, ReadOnlySpan<byte> currentTable, ReadOnlySpan<byte> newTable)
    {
        RequireTableLength(currentTable, nameof(currentTable));
        RequireTableLength(newTable, nameof(newTable));
        EnsureNoNewFactoryReset(KeyAction.ParseTable(currentTable), KeyAction.ParseTable(newTable));
        var opcode = layer == KeyLayer.Fn ? Opcode.SetFnKey : Opcode.SetKey;
        return new TransferRequest(opcode, KeyAction.TableLength) { Payload = newTable.ToArray() };
    }

    /// <summary>Refuses a table that puts the factory-reset function where it was not before.</summary>
    /// <param name="current">The slots now on the keyboard.</param>
    /// <param name="proposed">The slots to write.</param>
    /// <exception cref="InvalidOperationException">A slot would newly hold factory reset.</exception>
    public static void EnsureNoNewFactoryReset(IReadOnlyList<KeyAction> current, IReadOnlyList<KeyAction> proposed)
    {
        ArgumentNullException.ThrowIfNull(current);
        ArgumentNullException.ThrowIfNull(proposed);
        for (var slot = 0; slot < proposed.Count; slot++)
        {
            if (IsFactoryReset(proposed[slot]) && !(slot < current.Count && current[slot] == proposed[slot]))
            {
                throw new InvalidOperationException($"Slot {slot} would get the factory-reset function. Nothing written.");
            }
        }
    }

    private static bool IsFactoryReset(KeyAction action) =>
        action.Page == KeyActionPage.Function && action.FunctionNumber == KeyActionNames.FactoryResetFunction;

    private static void RequireTableLength(ReadOnlySpan<byte> table, string parameterName)
    {
        if (table.Length != KeyAction.TableLength)
        {
            throw new ArgumentException($"A key table has {KeyAction.TableLength} bytes, got {table.Length}.", parameterName);
        }
    }
}
