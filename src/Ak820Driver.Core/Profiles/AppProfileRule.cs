namespace Ak820Driver.Core.Profiles;

/// <summary>Lighting for one program.</summary>
/// <param name="Program">Process name without <c>.exe</c>, compared without case.</param>
/// <param name="Lighting">What to show while the program is in front.</param>
public sealed record AppProfileRule(string Program, ProfileLighting Lighting)
{
    /// <summary>Whether the rule is for this program.</summary>
    /// <param name="program">Process name without <c>.exe</c>.</param>
    /// <returns>True when the names match.</returns>
    public bool Matches(string? program) => string.Equals(Program, program, StringComparison.OrdinalIgnoreCase);
}
