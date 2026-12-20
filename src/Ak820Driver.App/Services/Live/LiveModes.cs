using Ak820Driver.Core.Input;
using Ak820Driver.Core.Layouts;
using Ak820Driver.Effects.Live;

namespace Ak820Driver.App.Services.Live;

/// <summary>The available live modes. Each one watches the PC only while it runs.</summary>
public static class LiveModes
{
    public const string TimerName = "timer";
    public const string RipplesName = "ripples";

    private static readonly TimeSpan ScreenInterval = TimeSpan.FromMilliseconds(66);
    private static readonly TimeSpan LoadInterval = TimeSpan.FromSeconds(1);

    public static IReadOnlyList<LiveMode> Create(KeyboardLayout layout, PomodoroTimer timer) =>
    [
        new(
            "ambient",
            "Screen colors",
            "Keys follow the colors of the main monitor.",
            "The screen is read in memory only and never saved. Protected video and some fullscreen games show up as black.",
            30,
            StartAmbient),
        new(
            "monitor",
            "System monitor",
            "CPU on the F-row, memory on the digits, GPU on Q to P.",
            "Longer and redder bars mean a higher load.",
            20,
            StartMonitor),
        new(
            TimerName,
            "Timer",
            "The F-row counts down focus time and breaks.",
            "The break starts by itself. The keyboard pulses softly when time is up.",
            20,
            () => new LiveModeRun(new PomodoroEffect(timer), null)),
        new(
            RipplesName,
            "Key ripples",
            "A ring spreads from every key you press.",
            "While this mode is on, the app sees which keys are pressed to place the rings. Nothing is saved or sent anywhere.",
            60,
            () => StartRipples(layout)),
    ];

    private static LiveModeRun StartAmbient()
    {
        var sampler = new LatestValueSampler<ScreenColors>("Screen colors", ScreenInterval, () => new ScreenReader());
        return new LiveModeRun(new ScreenAmbientEffect(() => sampler.Latest), sampler);
    }

    private static LiveModeRun StartMonitor()
    {
        var sampler = new LatestValueSampler<SystemLoad>("System load", LoadInterval, () => new SystemLoadReader());
        return new LiveModeRun(new SystemMonitorEffect(() => sampler.Latest ?? SystemLoad.Idle), sampler);
    }

    private static LiveModeRun StartRipples(KeyboardLayout layout)
    {
        var effect = new KeyRippleEffect();
        var watcher = new KeyPressWatcher(virtualKey =>
        {
            if (VirtualKeyMap.TryGetHidUsage(virtualKey, out var hidUsage) && layout.IndexOfHidUsage(hidUsage) is var position and >= 0)
            {
                effect.Press(position);
            }
        });
        return new LiveModeRun(effect, watcher);
    }
}
