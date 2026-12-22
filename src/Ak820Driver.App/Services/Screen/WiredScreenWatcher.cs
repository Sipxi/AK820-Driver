using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Screen;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ak820Driver.App.Services.Screen;

/// <summary>
/// Watches for the keyboard on the cable while the Screen page is open, and learns what its screen can
/// show once it appears: from the app's own cable connection when there is one, otherwise by asking the
/// keyboard. Runs on the UI thread; the checks themselves run in the background.
/// </summary>
public sealed partial class WiredScreenWatcher : ObservableObject
{
    private const string NoCableText = "Plug the keyboard in by USB cable to upload. The screen takes pictures only over the cable.";

    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(2);

    private readonly DispatcherTimer timer;
    private readonly KeyboardService keyboard;
    private bool isChecking;

    [ObservableProperty]
    private bool isCableConnected;

    [ObservableProperty]
    private WiredScreenInfo? info;

    [ObservableProperty]
    private string statusText = NoCableText;

    public WiredScreenWatcher(WiredScreen screen, KeyboardService keyboard)
    {
        Screen = screen;
        this.keyboard = keyboard;
        timer = new DispatcherTimer(CheckInterval, DispatcherPriority.Background, async (_, _) => await CheckAsync());
        timer.Stop();
    }

    public WiredScreen Screen { get; }

    public void Start()
    {
        timer.Start();
        _ = CheckAsync();
    }

    public void Stop() => timer.Stop();

    private async Task CheckAsync()
    {
        if (isChecking)
        {
            return;
        }

        isChecking = true;
        try
        {
            var attached = await Task.Run(Screen.IsAttached);
            if (attached != IsCableConnected)
            {
                IsCableConnected = attached;
                Info = null;
                StatusText = attached ? "Cable connected. Asking the keyboard about its screen…" : NoCableText;
            }

            if (attached && Info is null)
            {
                await ReadInfoAsync();
            }
        }
        finally
        {
            isChecking = false;
        }
    }

    private async Task ReadInfoAsync()
    {
        try
        {
            var screenInfo = keyboard.Connection is { Target: ConnectionTarget.Wired } cableConnection
                ? WiredScreenInfo.FromDeviceInfo(cableConnection.Info)
                : await Screen.ReadInfoAsync(CancellationToken.None);
            Info = screenInfo;
            StatusText = $"Connected by cable · firmware {screenInfo.FirmwareVersion} · up to {screenInfo.MaxFrames} frames";
            AppLog.Write($"Screen over cable: firmware {screenInfo.FirmwareVersion}, {screenInfo.MaxFrames} frames, {screenInfo.ByteOrder}");
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            StatusText = $"Cable connected, but the keyboard did not answer yet. Trying again… ({exception.Message})";
            AppLog.Write($"Screen info over cable failed: {exception.Message}");
        }
    }
}
