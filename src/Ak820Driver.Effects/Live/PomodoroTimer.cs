namespace Ak820Driver.Effects.Live;

/// <summary>What the timer is counting.</summary>
public enum PomodoroPhase
{
    /// <summary>Working time.</summary>
    Focus,

    /// <summary>Rest after the working time.</summary>
    Break,
}

/// <summary>The timer at one moment.</summary>
/// <param name="Phase">The current phase.</param>
/// <param name="IsRunning">Whether time is counting down.</param>
/// <param name="Remaining">Time left in the phase.</param>
/// <param name="RemainingShare">Time left as a share of the phase, 0..1.</param>
/// <param name="SincePhaseEnded">Time since a phase last ran out, or null when none did since the last start or reset.</param>
public sealed record PomodoroStatus(
    PomodoroPhase Phase, bool IsRunning, TimeSpan Remaining, double RemainingShare, TimeSpan? SincePhaseEnded);

/// <summary>
/// A focus and break timer. The break starts by itself when the focus time is over; after the break
/// the timer stops and waits for the next start. Safe to use from several threads.
/// </summary>
/// <param name="timeProvider">The clock.</param>
public sealed class PomodoroTimer(TimeProvider timeProvider)
{
    private readonly Lock gate = new();
    private TimeSpan focusDuration = TimeSpan.FromMinutes(25);
    private TimeSpan breakDuration = TimeSpan.FromMinutes(5);
    private PomodoroPhase phase = PomodoroPhase.Focus;
    private TimeSpan countedBeforePause;
    private long? runningSince;
    private long? phaseEndedAt;

    /// <summary>Sets the phase lengths. A phase already in progress keeps the time it has counted.</summary>
    /// <param name="focus">Length of the focus phase.</param>
    /// <param name="rest">Length of the break.</param>
    public void SetDurations(TimeSpan focus, TimeSpan rest)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(focus, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(rest, TimeSpan.Zero);
        lock (gate)
        {
            AdvancePhases();
            (focusDuration, breakDuration) = (focus, rest);
        }
    }

    /// <summary>Starts or continues counting.</summary>
    public void Start()
    {
        lock (gate)
        {
            AdvancePhases();
            runningSince ??= timeProvider.GetTimestamp();
        }
    }

    /// <summary>Stops counting and keeps the time left.</summary>
    public void Pause()
    {
        lock (gate)
        {
            AdvancePhases();
            countedBeforePause = Counted();
            runningSince = null;
        }
    }

    /// <summary>Goes back to a full, stopped focus phase.</summary>
    public void Reset()
    {
        lock (gate)
        {
            StopAtFullFocus();
            phaseEndedAt = null;
        }
    }

    /// <summary>Reads the timer.</summary>
    /// <returns>The current status.</returns>
    public PomodoroStatus Read()
    {
        lock (gate)
        {
            AdvancePhases();
            var remaining = PhaseDuration - Counted();
            remaining = remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
            return new PomodoroStatus(
                phase,
                runningSince is not null,
                remaining,
                remaining / PhaseDuration,
                phaseEndedAt is { } endedAt ? timeProvider.GetElapsedTime(endedAt) : null);
        }
    }

    private TimeSpan PhaseDuration => phase == PomodoroPhase.Focus ? focusDuration : breakDuration;

    private TimeSpan Counted() =>
        countedBeforePause + (runningSince is { } since ? timeProvider.GetElapsedTime(since) : TimeSpan.Zero);

    private void AdvancePhases()
    {
        while (runningSince is { } since && Counted() >= PhaseDuration)
        {
            var endedAt = since + ToTimestampTicks(PhaseDuration - countedBeforePause);
            phaseEndedAt = endedAt;
            if (phase == PomodoroPhase.Break)
            {
                StopAtFullFocus();
                return;
            }

            phase = PomodoroPhase.Break;
            countedBeforePause = TimeSpan.Zero;
            runningSince = endedAt;
        }
    }

    private void StopAtFullFocus()
    {
        phase = PomodoroPhase.Focus;
        countedBeforePause = TimeSpan.Zero;
        runningSince = null;
    }

    private long ToTimestampTicks(TimeSpan duration) => (long)(duration.TotalSeconds * timeProvider.TimestampFrequency);
}
