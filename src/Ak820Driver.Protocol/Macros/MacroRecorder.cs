namespace Ak820Driver.Protocol.Macros;

/// <summary>
/// Turns key presses and releases with their times into macro steps. A step waits until the next event;
/// the last step waits 0. Repeated presses of a key that is already down (keyboard auto-repeat) are
/// dropped, a release of a key pressed before recording started is dropped, and keys still down when
/// recording stops are released at the end, last pressed first, so the macro never leaves a key stuck.
/// </summary>
public sealed class MacroRecorder
{
    private readonly List<(byte Usage, bool IsPress, TimeSpan At)> events = [];
    private readonly List<byte> held = [];

    /// <summary>Number of steps recorded so far.</summary>
    public int StepCount => events.Count;

    /// <summary>Records a key going down.</summary>
    /// <param name="hidUsage">HID usage of the key.</param>
    /// <param name="at">Time since recording started.</param>
    public void Press(byte hidUsage, TimeSpan at)
    {
        if (!held.Contains(hidUsage))
        {
            held.Add(hidUsage);
            events.Add((hidUsage, true, at));
        }
    }

    /// <summary>Records a key going up.</summary>
    /// <param name="hidUsage">HID usage of the key.</param>
    /// <param name="at">Time since recording started.</param>
    public void Release(byte hidUsage, TimeSpan at)
    {
        if (held.Remove(hidUsage))
        {
            events.Add((hidUsage, false, at));
        }
    }

    /// <summary>The steps, with releases added for keys still down.</summary>
    /// <returns>The recorded steps.</returns>
    public IReadOnlyList<MacroAction> Finish()
    {
        var all = events.ToList();
        var end = all.Count > 0 ? all[^1].At : TimeSpan.Zero;
        all.AddRange(Enumerable.Reverse(held).Select(usage => (usage, false, end)));
        return all
            .Select((step, position) => new MacroAction(
                MacroActionKind.Keyboard,
                step.Usage,
                step.Item2,
                position + 1 < all.Count ? ToDelay(all[position + 1].Item3 - step.Item3) : 0))
            .ToArray();
    }

    private static int ToDelay(TimeSpan gap) => (int)Math.Clamp(Math.Round(gap.TotalMilliseconds), 0, ushort.MaxValue);
}
