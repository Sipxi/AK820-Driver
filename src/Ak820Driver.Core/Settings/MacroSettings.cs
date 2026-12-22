namespace Ak820Driver.Core.Settings;

/// <summary>Macro names. The keyboard stores only the steps, so the names live with the app.</summary>
/// <param name="Names">Name by macro slot.</param>
public sealed record MacroSettings(IReadOnlyDictionary<int, string> Names)
{
    /// <summary>No names.</summary>
    public static MacroSettings Default { get; } = new(new Dictionary<int, string>());

    /// <summary>Equal when both hold the same names, whatever dictionary type holds them.</summary>
    /// <param name="other">The other settings.</param>
    /// <returns>True when the names match.</returns>
    public bool Equals(MacroSettings? other) =>
        other is not null && Names.Count == other.Names.Count && Names.All(entry => other.Names.TryGetValue(entry.Key, out var name) && name == entry.Value);

    /// <inheritdoc />
    public override int GetHashCode() => Names.Count;
}
