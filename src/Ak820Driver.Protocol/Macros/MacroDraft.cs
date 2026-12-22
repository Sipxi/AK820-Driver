using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Protocol.Macros;

/// <summary>
/// Macros being edited. Knows what the keyboard holds and what will be written; every write replaces all
/// macros, so the draft is always the complete set.
/// </summary>
public sealed class MacroDraft
{
    private readonly int blockSpace;
    private SortedDictionary<int, IReadOnlyList<MacroAction>> stored;
    private SortedDictionary<int, IReadOnlyList<MacroAction>> pending;

    /// <summary>Starts a draft from the macros just read.</summary>
    /// <param name="macros">The stored macros.</param>
    /// <param name="blockSpace">Bytes for blocks on this keyboard.</param>
    public MacroDraft(IReadOnlyList<Macro> macros, int blockSpace = MacroStorageCodec.DefaultBlockSpace)
    {
        this.blockSpace = blockSpace;
        stored = ToDictionary(macros);
        pending = ToDictionary(macros);
    }

    /// <summary>The macros to write, by id.</summary>
    public IReadOnlyList<Macro> Macros => pending.Select(entry => new Macro(entry.Key, entry.Value)).ToArray();

    /// <summary>The macros on the keyboard, by id.</summary>
    public IReadOnlyList<Macro> StoredMacros => stored.Select(entry => new Macro(entry.Key, entry.Value)).ToArray();

    /// <summary>Block bytes the draft needs.</summary>
    public int BytesUsed => MacroStorageCodec.BlockBytes(Macros);

    /// <summary>Block bytes the keyboard has.</summary>
    public int BytesAvailable => blockSpace;

    /// <summary>True when the draft fits the keyboard.</summary>
    public bool Fits => BytesUsed <= blockSpace;

    /// <summary>True when something waits to be written.</summary>
    public bool HasChanges => ChangedIds.Count > 0;

    /// <summary>Ids that are new, changed or removed.</summary>
    public IReadOnlyList<int> ChangedIds =>
        stored.Keys.Union(pending.Keys)
            .Where(id => !stored.TryGetValue(id, out var before) || !pending.TryGetValue(id, out var after) || !before.SequenceEqual(after))
            .Order()
            .ToArray();

    /// <summary>Whether the keyboard holds this macro now.</summary>
    public bool IsStored(int id) => stored.ContainsKey(id);

    /// <summary>The steps of a macro in the draft, or null.</summary>
    public IReadOnlyList<MacroAction>? Steps(int id) => pending.GetValueOrDefault(id);

    /// <summary>The lowest free slot, or null when all 100 are taken.</summary>
    public int? FreeId() => Enumerable.Range(0, MacroStorage.SlotCount).Cast<int?>().FirstOrDefault(id => !pending.ContainsKey(id!.Value));

    /// <summary>Adds an empty macro in the lowest free slot.</summary>
    /// <returns>Its id.</returns>
    /// <exception cref="InvalidOperationException">All slots are taken.</exception>
    public int Add()
    {
        var id = FreeId() ?? throw new InvalidOperationException("All 100 macro slots are taken.");
        pending[id] = [];
        return id;
    }

    /// <summary>Replaces a macro's steps.</summary>
    public void SetSteps(int id, IReadOnlyList<MacroAction> steps)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(id);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(id, MacroStorage.SlotCount);
        pending[id] = steps.ToArray();
    }

    /// <summary>Removes a macro.</summary>
    public void Remove(int id) => pending.Remove(id);

    /// <summary>Drops every pending change.</summary>
    public void Discard() => pending = new SortedDictionary<int, IReadOnlyList<MacroAction>>(stored);

    /// <summary>Records what the keyboard holds after a write. Macros without steps are not stored and disappear.</summary>
    public void Accept(IReadOnlyList<Macro> readBack)
    {
        stored = ToDictionary(readBack);
        pending = ToDictionary(readBack);
    }

    private static SortedDictionary<int, IReadOnlyList<MacroAction>> ToDictionary(IEnumerable<Macro> macros) =>
        new(macros.ToDictionary(macro => macro.Id, macro => (IReadOnlyList<MacroAction>)macro.Actions.ToArray()));
}
