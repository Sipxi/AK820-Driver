namespace Ak820Driver.Core.Profiles;

/// <summary>
/// Remembers the usual lighting while a profile is active and gives it back afterwards. Changes made by
/// hand during a profile belong to that profile only and end with it.
/// </summary>
public sealed class AppProfileSwitcher
{
    /// <summary>The lighting to return to, or null when no profile is active.</summary>
    public LightingSelection? Usual { get; private set; }

    /// <summary>The active profile, or null.</summary>
    public AppProfileRule? ActiveRule { get; private set; }

    /// <summary>Switches to a program's profile, or back to the usual lighting.</summary>
    /// <param name="rule">The profile of the program now in front, or null when it has none.</param>
    /// <param name="current">What is shown now.</param>
    /// <returns>What to show, or null when nothing has to change.</returns>
    public LightingSelection? SwitchTo(AppProfileRule? rule, LightingSelection current)
    {
        ArgumentNullException.ThrowIfNull(current);
        ActiveRule = rule;
        if (rule is null)
        {
            var restored = Usual;
            Usual = null;
            return restored;
        }

        Usual ??= current;
        return rule.Lighting.ApplyTo(Usual);
    }
}
