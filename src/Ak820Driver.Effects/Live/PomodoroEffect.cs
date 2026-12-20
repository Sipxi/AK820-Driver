using Ak820Driver.Core.Lighting;

namespace Ak820Driver.Effects.Live;

/// <summary>
/// Shows the timer on the F-row, which goes dark from right to left as time passes. When a phase
/// runs out the whole board pulses softly a few times in the color of the next phase.
/// </summary>
/// <param name="timer">The timer to show.</param>
public sealed class PomodoroEffect(PomodoroTimer timer) : IFrameEffect
{
    private const int PulseCount = 3;
    private const double StoppedBrightness = 0.35;
    private static readonly TimeSpan PulseDuration = TimeSpan.FromSeconds(1.5);
    private static readonly RgbColor FocusColor = new(0xFF, 0x6A, 0x10);
    private static readonly RgbColor BreakColor = new(0x20, 0xE0, 0x60);

    /// <inheritdoc />
    public string Name => "timer";

    /// <inheritdoc />
    public RgbColor[] Render(EffectFrameContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var status = timer.Read();
        var color = status.Phase == PomodoroPhase.Focus ? FocusColor : BreakColor;
        var frame = new RgbColor[context.Layout.Keys.Count];
        Array.Fill(frame, color.Scale(PulseStrength(status.SincePhaseEnded)));

        var bar = KeyBar.FromNames(context.Layout, KeyRows.Function);
        var barColor = color.Scale(status.IsRunning ? 1 : StoppedBrightness);
        for (var index = 0; index < bar.Positions.Count; index++)
        {
            var position = bar.Positions[index];
            frame[position] = RgbColor.Mix(frame[position], barColor, bar.FillOf(index, status.RemainingShare));
        }

        return frame;
    }

    private static double PulseStrength(TimeSpan? sincePhaseEnded) =>
        sincePhaseEnded is { } elapsed && elapsed < PulseDuration * PulseCount
            ? Math.Pow(Math.Sin(Math.PI * (elapsed / PulseDuration)), 2)
            : 0;
}
