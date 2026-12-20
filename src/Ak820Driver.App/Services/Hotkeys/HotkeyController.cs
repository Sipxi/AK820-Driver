using Ak820Driver.Core.Hotkeys;
using Ak820Driver.Core.Settings;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ak820Driver.App.Services.Hotkeys;

/// <summary>
/// Keeps the global hotkeys registered as configured and runs their actions. All hotkeys are
/// released while a new combination is recorded, so the app can see the keys. Lives on the UI thread.
/// </summary>
public sealed partial class HotkeyController : ObservableObject, IDisposable
{
    private const double BrightnessStep = 0.1;

    private readonly MusicController music;
    private readonly GlobalHotkeyListener listener = new();
    private HotkeyBinding? recordingBinding;
    private int latestRegistration;

    [ObservableProperty]
    private bool isEnabled;

    public HotkeyController(MusicController music, HotkeySettings settings)
    {
        this.music = music;
        isEnabled = settings.Enabled;
        Bindings =
        [
            CreateBinding(HotkeyAction.ToggleMusic, "Music on or off", settings),
            CreateBinding(HotkeyAction.NextEffect, "Next music effect", settings),
            CreateBinding(HotkeyAction.NextPalette, "Lo-fi colors on or off", settings),
            CreateBinding(HotkeyAction.BrightnessUp, "Music brighter", settings),
            CreateBinding(HotkeyAction.BrightnessDown, "Music darker", settings),
        ];
        listener.Pressed += id => Dispatcher.UIThread.Post(() => Run((HotkeyAction)id));
        RegisterCurrent();
    }

    /// <summary>Raised when something that has to be saved changes.</summary>
    public event Action? SettingsChanged;

    public IReadOnlyList<HotkeyBinding> Bindings { get; }

    public HotkeySettings Settings => new(
        IsEnabled,
        TextOf(HotkeyAction.ToggleMusic),
        TextOf(HotkeyAction.NextEffect),
        TextOf(HotkeyAction.NextPalette),
        TextOf(HotkeyAction.BrightnessUp),
        TextOf(HotkeyAction.BrightnessDown));

    public void Dispose() => listener.Dispose();

    /// <summary>Starts waiting for a new combination for a binding.</summary>
    public void StartRecording(HotkeyBinding binding)
    {
        StopRecording();
        recordingBinding = binding;
        binding.IsRecording = true;
        binding.Problem = string.Empty;
        RegisterCurrent();
    }

    /// <summary>Stops recording and keeps the old combination. Does nothing when not recording.</summary>
    public void StopRecording()
    {
        if (recordingBinding is null)
        {
            return;
        }

        recordingBinding.IsRecording = false;
        recordingBinding = null;
        RegisterCurrent();
    }

    /// <summary>Uses the pressed keys for the recording binding, or explains why they cannot be used.</summary>
    public void Record(HotkeyModifiers modifiers, int virtualKey)
    {
        if (recordingBinding is not { } binding)
        {
            return;
        }

        if (HotkeyGesture.TryCreate(modifiers, virtualKey) is not { } gesture)
        {
            binding.Problem = "Use at least two of Ctrl, Alt, Shift and Win with a letter, digit, F-key or arrow.";
            return;
        }

        if (Bindings.FirstOrDefault(other => other != binding && other.Gesture == gesture) is { } conflicting)
        {
            binding.Problem = $"{gesture} is already used for \"{conflicting.Title}\".";
            return;
        }

        binding.Gesture = gesture;
        StopRecording();
        SettingsChanged?.Invoke();
    }

    /// <summary>Puts the default combinations back.</summary>
    public void ResetToDefaults()
    {
        foreach (var binding in Bindings)
        {
            binding.Gesture = HotkeySettings.Default.GestureFor(binding.Action);
        }

        StopRecording();
        RegisterCurrent();
        SettingsChanged?.Invoke();
    }

    partial void OnIsEnabledChanged(bool value)
    {
        RegisterCurrent();
        SettingsChanged?.Invoke();
    }

    private static HotkeyBinding CreateBinding(HotkeyAction action, string title, HotkeySettings settings) =>
        new(action, title, settings.GestureFor(action));

    private static bool RepeatsWhileHeld(HotkeyAction action) => action is HotkeyAction.BrightnessUp or HotkeyAction.BrightnessDown;

    private string TextOf(HotkeyAction action) => Bindings.First(binding => binding.Action == action).Gesture.ToString();

    private async void RegisterCurrent()
    {
        var registration = ++latestRegistration;
        var wanted = IsEnabled && recordingBinding is null ? Bindings : [];
        var refusedIds = await listener.ReplaceAsync(
            [.. wanted.Select(binding => new HotkeyRegistration((int)binding.Action, binding.Gesture, RepeatsWhileHeld(binding.Action)))]);
        if (registration != latestRegistration || recordingBinding is not null)
        {
            return;
        }

        foreach (var binding in Bindings)
        {
            binding.Problem = refusedIds.Contains((int)binding.Action) ? "Another program uses this combination. Choose a different one." : string.Empty;
            if (binding.HasProblem)
            {
                AppLog.Write($"Hotkey {binding.Gesture} for {binding.Action} is taken by another program");
            }
        }
    }

    private void Run(HotkeyAction action)
    {
        AppLog.Write($"Hotkey pressed: {action}");
        switch (action)
        {
            case HotkeyAction.ToggleMusic:
                music.IsEnabled = !music.IsEnabled;
                break;
            case HotkeyAction.NextEffect:
                music.SelectNextEffect();
                break;
            case HotkeyAction.NextPalette:
                music.SelectNextPalette();
                break;
            case HotkeyAction.BrightnessUp:
                music.AdjustBrightness(BrightnessStep);
                break;
            case HotkeyAction.BrightnessDown:
                music.AdjustBrightness(-BrightnessStep);
                break;
        }
    }
}
