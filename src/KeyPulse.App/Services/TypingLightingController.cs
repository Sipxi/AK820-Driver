using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using KeyPulse.Core.Input;
using KeyPulse.Core.Layouts;
using KeyPulse.Core.Lighting;
using KeyPulse.Device.Commands;
using KeyPulse.Effects.Rendering;
using KeyPulse.Effects.Typing;
using KeyPulse.Protocol.Commands;

namespace KeyPulse.App.Services;

/// <summary>
/// Runs the dark-on-press typing effect while it is switched on, the keyboard is connected and music
/// is not playing. The keyboard hook exists only while the effect runs. Lives on the UI thread.
/// </summary>
public sealed partial class TypingLightingController : ObservableObject, IDisposable
{
    private const int FramesPerSecond = 60;
    private const double MaxDeviceBrightness = 6;

    private readonly KeyboardService keyboard;
    private readonly MusicController music;
    private readonly LightingController lighting;
    private readonly KeyboardLayout layout;
    private readonly DarkOnPressEffect effect = new();
    private LiveEffectSession? session;
    private LowLevelKeyboardHook? hook;

    [ObservableProperty]
    private bool isEnabled;

    [ObservableProperty]
    private bool isRunning;

    public TypingLightingController(KeyboardService keyboard, MusicController music, LightingController lighting, KeyboardLayout layout)
    {
        this.keyboard = keyboard;
        this.music = music;
        this.lighting = lighting;
        this.layout = layout;
        keyboard.Connected += _ => Update();
        keyboard.Disconnected += Stop;
        music.PropertyChanged += (_, eventArgs) =>
        {
            if (eventArgs.PropertyName == nameof(MusicController.IsRunning))
            {
                Update();
            }
        };
        lighting.PropertyChanged += (_, eventArgs) =>
        {
            if (eventArgs.PropertyName is nameof(LightingController.Color) or nameof(LightingController.Brightness))
            {
                ApplyLook();
            }
            else if (eventArgs.PropertyName == nameof(LightingController.SelectedMode)
                     && lighting.SelectedMode.Id != LightingModeCatalog.StaticModeId)
            {
                // Picking another keyboard mode means the user wants that mode, not the typing effect.
                IsEnabled = false;
            }
        };
    }

    public void Dispose() => Stop();

    partial void OnIsEnabledChanged(bool value)
    {
        // The keyboard keeps a static glow in the same color for when KeyPulse is not running.
        if (value && lighting.IsReady && lighting.SelectedMode.Id != LightingModeCatalog.StaticModeId)
        {
            lighting.SelectedMode = LightingModeCatalog.Find(LightingModeCatalog.StaticModeId)!;
        }

        Update();
    }

    private void Update()
    {
        var shouldRun = IsEnabled && keyboard.Connection is not null && !music.IsRunning;
        if (shouldRun && session is null)
        {
            Start();
        }
        else if (!shouldRun)
        {
            Stop();
        }
    }

    private void Start()
    {
        ApplyLook();
        session = new LiveEffectSession(layout, effect, new Dongle24GFrameSink(keyboard.Connection!.Client), FramesPerSecond)
        {
            Brightness = lighting.Brightness / MaxDeviceBrightness,
        };
        session.Failed += _ => Dispatcher.UIThread.Post(() =>
        {
            Stop();
            keyboard.ReportConnectionLost();
        });
        hook = new LowLevelKeyboardHook();
        hook.KeyPressed += OnKeyPressed;
        session.Start();
        IsRunning = true;
    }

    private void Stop()
    {
        hook?.Dispose();
        hook = null;
        session?.Dispose();
        session = null;
        IsRunning = false;
    }

    private void ApplyLook()
    {
        effect.Color = lighting.Color;
        if (session is not null)
        {
            session.Brightness = lighting.Brightness / MaxDeviceBrightness;
        }
    }

    private void OnKeyPressed(int virtualKey)
    {
        if (VirtualKeyMap.TryGetHidUsage(virtualKey, out var hidUsage))
        {
            effect.OnKeyPressed(layout.IndexOfHidUsage(hidUsage));
        }
    }
}
