using Ak820Driver.Core.Hotkeys;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ak820Driver.App.Services.Hotkeys;

/// <summary>The key combination of one action, and what is wrong with it, if anything.</summary>
public sealed partial class HotkeyBinding(HotkeyAction action, string title, HotkeyGesture gesture) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ButtonText))]
    private HotkeyGesture gesture = gesture;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ButtonText))]
    private bool isRecording;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblem))]
    private string problem = string.Empty;

    public HotkeyAction Action { get; } = action;

    public string Title { get; } = title;

    public bool HasProblem => Problem.Length > 0;

    public string ButtonText => IsRecording ? "Press new keys, Esc cancels" : Gesture.ToString();
}
