using CommunityToolkit.Mvvm.ComponentModel;
using KeyPulse.App.Services;
using KeyPulse.Core.Audio;
using KeyPulse.Core.Layouts;
using KeyPulse.Core.Lighting;
using KeyPulse.Effects.Music;

namespace KeyPulse.App.ViewModels;

public sealed partial class MusicPageViewModel : PageViewModel
{
    [ObservableProperty]
    private EffectOption selectedEffect;

    [ObservableProperty]
    private IReadOnlyList<RgbColor>? previewFrame;

    [ObservableProperty]
    private IReadOnlyList<float>? previewBands;

    public MusicPageViewModel(MusicController music, KeyboardService keyboard)
        : base("Music", "♪")
    {
        Music = music;
        Keyboard = keyboard;
        EffectOptions = EffectOption.Describe(music.Effects);
        selectedEffect = EffectOptions.First(option => option.Effect == music.SelectedEffect);
        music.PreviewUpdated += OnPreviewUpdated;
        music.PropertyChanged += (_, eventArgs) =>
        {
            if (eventArgs.PropertyName == nameof(MusicController.SelectedEffect))
            {
                SelectedEffect = EffectOptions.First(option => option.Effect == music.SelectedEffect);
            }
        };
    }

    public MusicController Music { get; }

    public KeyboardService Keyboard { get; }

    public IReadOnlyList<EffectOption> EffectOptions { get; }

    public KeyboardLayout Layout => Music.Layout;

    public IReadOnlyList<int> FrameRateOptions { get; } = [30, 60];

    public IReadOnlyList<MusicPalette> Palettes => MusicPalette.All;

    partial void OnSelectedEffectChanged(EffectOption value) => Music.SelectedEffect = value.Effect;

    private void OnPreviewUpdated(RgbColor[]? frame, AudioFeatures audio)
    {
        PreviewFrame = frame;
        PreviewBands = audio.Bands;
    }
}
