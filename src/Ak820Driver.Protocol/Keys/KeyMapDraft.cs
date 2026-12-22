namespace Ak820Driver.Protocol.Keys;

/// <summary>One pending change.</summary>
/// <param name="Layer">The key table or the Fn layer.</param>
/// <param name="Slot">The slot.</param>
/// <param name="Before">What the keyboard holds now.</param>
/// <param name="After">What will be written.</param>
public sealed record KeyChange(KeyLayer Layer, int Slot, KeyAction Before, KeyAction After);

/// <summary>
/// Changes to the key table and the Fn layer that have not been written yet. Knows what the keyboard
/// holds, what will be written, and the factory Fn layer. Only actions from <see cref="KeyActionCatalog"/>
/// can be set, so factory reset can never be added.
/// </summary>
public sealed class KeyMapDraft
{
    private readonly Dictionary<KeyLayer, byte[]> stored;
    private readonly Dictionary<KeyLayer, byte[]> pending;
    private readonly byte[] factoryFnLayer;

    /// <summary>Starts a draft from the tables just read.</summary>
    /// <param name="keyTable">The key table.</param>
    /// <param name="fnLayer">The Fn layer.</param>
    /// <param name="factoryFnLayer">The default Fn layer the keyboard reports.</param>
    public KeyMapDraft(byte[] keyTable, byte[] fnLayer, byte[] factoryFnLayer)
    {
        foreach (var table in new[] { keyTable, fnLayer, factoryFnLayer })
        {
            if (table.Length != KeyAction.TableLength)
            {
                throw new ArgumentException($"A key table has {KeyAction.TableLength} bytes, got {table.Length}.");
            }
        }

        stored = new() { [KeyLayer.Normal] = keyTable.ToArray(), [KeyLayer.Fn] = fnLayer.ToArray() };
        pending = new() { [KeyLayer.Normal] = keyTable.ToArray(), [KeyLayer.Fn] = fnLayer.ToArray() };
        this.factoryFnLayer = factoryFnLayer.ToArray();
    }

    /// <summary>True when something waits to be written.</summary>
    public bool HasChanges => Changes.Count > 0;

    /// <summary>Every pending change, key table first.</summary>
    public IReadOnlyList<KeyChange> Changes =>
        new[] { KeyLayer.Normal, KeyLayer.Fn }
            .SelectMany(layer => Enumerable.Range(0, KeyAction.SlotCount)
                .Select(slot => new KeyChange(layer, slot, Stored(layer, slot), Current(layer, slot)))
                .Where(change => change.Before != change.After))
            .ToArray();

    /// <summary>What the keyboard holds in a slot.</summary>
    public KeyAction Stored(KeyLayer layer, int slot) => Slot(stored[layer], slot);

    /// <summary>What a slot will hold once written.</summary>
    public KeyAction Current(KeyLayer layer, int slot) => Slot(pending[layer], slot);

    /// <summary>The factory action of a slot on the Fn layer.</summary>
    public KeyAction FactoryFn(int slot) => Slot(factoryFnLayer, slot);

    /// <summary>The whole table as stored on the keyboard.</summary>
    public byte[] StoredTable(KeyLayer layer) => stored[layer].ToArray();

    /// <summary>The whole table to write.</summary>
    public byte[] PendingTable(KeyLayer layer) => pending[layer].ToArray();

    /// <summary>True when a layer has changes.</summary>
    public bool HasChangesIn(KeyLayer layer) => !stored[layer].AsSpan().SequenceEqual(pending[layer]);

    /// <summary>Sets a slot.</summary>
    /// <exception cref="ArgumentException">The action is not one the app offers.</exception>
    public void Set(KeyLayer layer, int slot, KeyAction action)
    {
        if (!KeyActionCatalog.IsOffered(action))
        {
            throw new ArgumentException($"{action} is not an action the app writes.", nameof(action));
        }

        pending[layer] = KeyAction.WithSlot(pending[layer], slot, action);
    }

    /// <summary>
    /// Gives a slot back its factory action: page 0 on the key table (the firmware decides), the factory
    /// action on the Fn layer. Factory reset is never brought back; that slot keeps what it holds now.
    /// </summary>
    public void ResetSlot(KeyLayer layer, int slot)
    {
        var factory = layer == KeyLayer.Fn ? FactoryFn(slot) : default;
        var safe = IsFactoryReset(factory) ? Stored(layer, slot) : factory;
        pending[layer] = KeyAction.WithSlot(pending[layer], slot, safe);
    }

    /// <summary>
    /// Puts the factory Fn layer in the draft. A slot where the factory layer has factory reset keeps
    /// what the keyboard holds now, so restoring never adds it back.
    /// </summary>
    public void ResetFnLayerToFactory()
    {
        var table = factoryFnLayer.ToArray();
        for (var slot = 0; slot < KeyAction.SlotCount; slot++)
        {
            if (IsFactoryReset(Slot(factoryFnLayer, slot)))
            {
                table = KeyAction.WithSlot(table, slot, Stored(KeyLayer.Fn, slot));
            }
        }

        pending[KeyLayer.Fn] = table;
    }

    /// <summary>Puts whole tables in the draft, for restoring a backup. Factory reset may stay where the keyboard has it.</summary>
    public void LoadPending(KeyLayer layer, byte[] table)
    {
        KeyTableWrite.EnsureNoNewFactoryReset(KeyAction.ParseTable(stored[layer]), KeyAction.ParseTable(table));
        pending[layer] = table.ToArray();
    }

    /// <summary>Drops every pending change.</summary>
    public void Discard()
    {
        pending[KeyLayer.Normal] = stored[KeyLayer.Normal].ToArray();
        pending[KeyLayer.Fn] = stored[KeyLayer.Fn].ToArray();
    }

    /// <summary>Records what the keyboard holds after a write.</summary>
    public void Accept(KeyLayer layer, byte[] readBack)
    {
        stored[layer] = readBack.ToArray();
        pending[layer] = readBack.ToArray();
    }

    private static bool IsFactoryReset(KeyAction action) =>
        action.Page == KeyActionPage.Function && action.FunctionNumber == KeyActionNames.FactoryResetFunction;

    private static KeyAction Slot(byte[] table, int slot)
    {
        var offset = slot * KeyAction.SlotLength;
        return new KeyAction(table[offset], table[offset + 1], table[offset + 2], table[offset + 3]);
    }
}
