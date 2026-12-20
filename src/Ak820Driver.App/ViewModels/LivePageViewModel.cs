using System.ComponentModel;
using Ak820Driver.App.Services;
using Ak820Driver.App.Services.Live;
using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Effects.Music;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ak820Driver.App.ViewModels;

public sealed partial class LivePageViewModel : PageViewModel
{
    [ObservableProperty]
    private IReadOnlyList<RgbColor>? previewFrame;

    public LivePageViewModel(LiveController live, PomodoroController pomodoro, KeyboardService keyboard)
        : base("Live", "✦")
    {
        Live = live;
        Pomodoro = pomodoro;
        Keyboard = keyboard;
        live.PreviewUpdated += frame => PreviewFrame = frame;
        live.PropertyChanged += OnLiveChanged;
    }

    public LiveController Live { get; }

    public PomodoroController Pomodoro { get; }

    public KeyboardService Keyboard { get; }

    public KeyboardLayout Layout => Live.Layout;

    public IReadOnlyList<MusicPalette> Palettes => MusicPalette.All;

    public bool ShowsTimer => Live.SelectedMode.Name == LiveModes.TimerName;

    public bool ShowsPalette => Live.SelectedMode.Name == LiveModes.RipplesName;

    public bool HasProblem => Live.Problem.Length > 0;

    private void OnLiveChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        switch (eventArgs.PropertyName)
        {
            case nameof(LiveController.SelectedMode):
                OnPropertyChanged(nameof(ShowsTimer));
                OnPropertyChanged(nameof(ShowsPalette));
                break;
            case nameof(LiveController.Problem):
                OnPropertyChanged(nameof(HasProblem));
                break;
        }
    }
}
