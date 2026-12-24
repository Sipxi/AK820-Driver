using Ak820Driver.Core.Profiles;

namespace Ak820Driver.Core.Settings;

/// <summary>Lighting per program.</summary>
/// <param name="Enabled">Lighting follows the program in front.</param>
/// <param name="Rules">One rule per program.</param>
public sealed record AppProfileSettings(bool Enabled, IReadOnlyList<AppProfileRule> Rules)
{
    /// <summary>Off, no rules.</summary>
    public static AppProfileSettings Default { get; } = new(false, []);

    /// <summary>Equal when both hold the same rules in the same order, whatever list type holds them.</summary>
    /// <param name="other">The other settings.</param>
    /// <returns>True when everything matches.</returns>
    public bool Equals(AppProfileSettings? other) => other is not null && Enabled == other.Enabled && Rules.SequenceEqual(other.Rules);

    /// <inheritdoc />
    public override int GetHashCode() => HashCode.Combine(Enabled, Rules.Count);
}
