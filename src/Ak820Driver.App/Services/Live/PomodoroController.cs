using Ak820Driver.Core.Settings;
using Ak820Driver.Effects.Live;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ak820Driver.App.Services.Live;

/// <summary>The timer's buttons, lengths and display text. Lives on the UI thread.</summary>
public sealed partial class PomodoroController : ObservableObject
{
    private readonly DispatcherTimer refreshTimer;

    [ObservableProperty]
    private double focusMinutes;

    [ObservableProperty]
    private double breakMinutes;

    [ObservableProperty]
    private string remainingText = string.Empty;

    [ObservableProperty]
    private string phaseText = string.Empty;

    [ObservableProperty]
    private string startPauseText = string.Empty;

    public PomodoroController(PomodoroTimer timer, LiveSettings settings)
    {
        Timer = timer;
        focusMinutes = Math.Clamp(settings.FocusMinutes, MinimumFocusMinutes, MaximumFocusMinutes);
        breakMinutes = Math.Clamp(settings.BreakMinutes, MinimumBreakMinutes, MaximumBreakMinutes);
        refreshTimer = new DispatcherTimer(TimeSpan.FromMilliseconds(250), DispatcherPriority.Background, (_, _) => Refresh());
        ApplyDurations();
    }

    public PomodoroTimer Timer { get; }

    public double MinimumFocusMinutes => 5;

    public double MaximumFocusMinutes => 90;

    public double MinimumBreakMinutes => 1;

    public double MaximumBreakMinutes => 30;

    [RelayCommand]
    private void StartOrPause()
    {
        if (Timer.Read().IsRunning)
        {
            Timer.Pause();
        }
        else
        {
            Timer.Start();
        }

        Refresh();
    }

    [RelayCommand]
    private void Reset()
    {
        Timer.Reset();
        Refresh();
    }

    partial void OnFocusMinutesChanged(double value) => ApplyDurations();

    partial void OnBreakMinutesChanged(double value) => ApplyDurations();

    private void ApplyDurations()
    {
        Timer.SetDurations(TimeSpan.FromMinutes(Math.Round(FocusMinutes)), TimeSpan.FromMinutes(Math.Round(BreakMinutes)));
        Refresh();
    }

    private void Refresh()
    {
        var status = Timer.Read();
        var wholeSeconds = (int)Math.Ceiling(status.Remaining.TotalSeconds);
        RemainingText = $"{wholeSeconds / 60}:{wholeSeconds % 60:00}";
        PhaseText = status.Phase == PomodoroPhase.Focus ? "Focus" : "Break";
        StartPauseText = status.IsRunning ? "Pause" : "Start";

        // The text only changes while the timer runs.
        refreshTimer.IsEnabled = status.IsRunning;
    }
}
