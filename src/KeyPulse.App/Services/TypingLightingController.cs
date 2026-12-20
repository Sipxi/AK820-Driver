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

    [ObservableProperty]
    private string statusText = string.Empty;

    private int pressesSinceStart;
    private int mappedPressesSinceStart;
    private int framesSinceStart;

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
        StatusText = (IsEnabled, keyboard.Connection, music.IsRunning) switch
        {
            (false, _, _) => string.Empty,
            (true, null, _) => "Waiting for the keyboard.",
            (true, _, true) => "Paused while music mode is on.",
            _ => "Running.",
        };
        AppLog.Write($"Dark on press: enabled={IsEnabled}, connected={keyboard.Connection is not null}, music={music.IsRunning}, running={session is not null}");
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
        AppLog.Write("Dark on press: starting");
        pressesSinceStart = 0;
        mappedPressesSinceStart = 0;
        framesSinceStart = 0;
        ApplyLook();
        session = new LiveEffectSession(layout, effect, new Dongle24GFrameSink(keyboard.Connection!.Client), FramesPerSecond)
        {
            Brightness = lighting.Brightness / MaxDeviceBrightness,
        };
        session.FrameRendered += _ =>
        {
            if (Interlocked.Increment(ref framesSinceStart) == 1)
            {
                AppLog.Write("Dark on press: first frame sent");
            }
        };
        session.Failed += exception => Dispatcher.UIThread.Post(() =>
        {
            AppLog.Write($"Dark on press: stream failed: {exception.Message}");
            Stop();
            keyboard.ReportConnectionLost();
        });
        try
        {
            hook = new LowLevelKeyboardHook();
            hook.KeyPressed += OnKeyPressed;
            AppLog.Write("Dark on press: keyboard hook installed");
        }
        catch (System.ComponentModel.Win32Exception exception)
        {
            AppLog.Write($"Dark on press: keyboard hook failed: {exception.Message}");
            StatusText = $"Could not watch the keyboard: {exception.Message}";
        }

        session.Start();
        IsRunning = true;
    }

    private void Stop()
    {
        if (session is not null)
        {
            AppLog.Write($"Dark on press: stopping after {framesSinceStart} frames, {pressesSinceStart} key presses, {mappedPressesSinceStart} on the board");
        }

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
        if (pressesSinceStart++ == 0)
        {
            AppLog.Write("Dark on press: first key press received");
        }

        if (VirtualKeyMap.TryGetHidUsage(virtualKey, out var hidUsage) && layout.IndexOfHidUsage(hidUsage) is var position and >= 0)
        {
            mappedPressesSinceStart++;
            effect.OnKeyPressed(position);
        }
    }
}
