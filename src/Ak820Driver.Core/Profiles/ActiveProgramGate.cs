namespace Ak820Driver.Core.Profiles;

/// <summary>
/// Follows the program in front, but only believes a change once it has lasted for the settle time,
/// so a quick Alt+Tab does not make the lighting flicker.
/// </summary>
/// <param name="settleTime">How long a program must stay in front.</param>
public sealed class ActiveProgramGate(TimeSpan settleTime)
{
    private string? candidate;
    private DateTimeOffset candidateSince;

    /// <summary>The program that counts as active, or null before the first one settled.</summary>
    public string? Settled { get; private set; }

    /// <summary>Looks at which program is in front now.</summary>
    /// <param name="program">Process name, or null when Windows reports none; null never replaces a program.</param>
    /// <param name="now">The current time.</param>
    /// <returns>True when <see cref="Settled"/> has just changed.</returns>
    public bool Observe(string? program, DateTimeOffset now)
    {
        if (program is null || IsSame(program, Settled))
        {
            candidate = null;
            return false;
        }

        if (!IsSame(program, candidate))
        {
            candidate = program;
            candidateSince = now;
        }

        if (now - candidateSince < settleTime)
        {
            return false;
        }

        Settled = program;
        candidate = null;
        return true;
    }

    /// <summary>Forgets everything, as if just created.</summary>
    public void Reset()
    {
        candidate = null;
        Settled = null;
    }

    private static bool IsSame(string? first, string? second) => string.Equals(first, second, StringComparison.OrdinalIgnoreCase);
}
