using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Streaming;
using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Safety;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ak820Driver.App.Services;

/// <summary>
/// Keeps a connection to the keyboard in the background: finds the dongle, opens the live stream,
/// notices when it disappears and reconnects. Properties change on the UI thread.
/// </summary>
public sealed partial class KeyboardService : ObservableObject, IDisposable
{
    private static readonly TimeSpan SearchInterval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan AsleepRetryInterval = TimeSpan.FromSeconds(10);

    private readonly ControlCollectionLocator locator;
    private readonly CancellationTokenSource stop = new();
    private LiveStreamConnection? connection;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsConnected))]
    private KeyboardConnectionState state = KeyboardConnectionState.Searching;

    [ObservableProperty]
    private string statusText = "Looking for the keyboard…";

    [ObservableProperty]
    private DeviceInfo? deviceInfo;

    public KeyboardService(ControlCollectionLocator locator)
    {
        this.locator = locator;
        _ = Task.Run(() => WatchAsync(stop.Token));
    }

    /// <summary>Raised on the UI thread when a stream connection opens.</summary>
    public event Action<LiveStreamConnection>? Connected;

    /// <summary>Raised on the UI thread when the stream connection is gone.</summary>
    public event Action? Disconnected;

    public bool IsConnected => State == KeyboardConnectionState.Connected;

    /// <summary>The open stream connection, or null.</summary>
    public LiveStreamConnection? Connection => connection;

    /// <summary>Called by users of the connection when I/O failed, so the service drops it and searches again.</summary>
    public void ReportConnectionLost() => Dispatcher.UIThread.Post(DropConnection);

    public void Dispose()
    {
        stop.Cancel();
        DropConnection();
        stop.Dispose();
    }

    private async Task WatchAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var wait = connection is null ? await TryConnectAsync(cancellationToken) : CheckStillAttached();
            try
            {
                await Task.Delay(wait, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                return;
            }
        }
    }

    private async Task<TimeSpan> TryConnectAsync(CancellationToken cancellationToken)
    {
        if (locator.Find(ConnectionTarget.Dongle) is null)
        {
            var wired = locator.Find(ConnectionTarget.Wired) is not null;
            SetState(
                wired ? KeyboardConnectionState.WiredOnly : KeyboardConnectionState.Searching,
                wired ? "Connected by cable. Live lighting needs the 2.4G dongle for now." : "Looking for the keyboard…");
            return SearchInterval;
        }

        try
        {
            var result = await LiveStreamConnection.TryOpenAsync(locator, NullPacketLog.Instance, cancellationToken, OpcodeAllowlists.DesktopApp);
            if (result.Connection is { } opened)
            {
                Dispatcher.UIThread.Post(() => OnOpened(opened));
                return SearchInterval;
            }

            SetState(KeyboardConnectionState.Unsupported, result.FailureReason ?? "Unsupported keyboard.");
            return AsleepRetryInterval;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException)
        {
            SetState(KeyboardConnectionState.Asleep, "Dongle found, keyboard is asleep. Press any key.");
            return AsleepRetryInterval;
        }
    }

    private TimeSpan CheckStillAttached()
    {
        if (locator.Find(ConnectionTarget.Dongle) is null)
        {
            Dispatcher.UIThread.Post(DropConnection);
        }

        return SearchInterval;
    }

    private void OnOpened(LiveStreamConnection opened)
    {
        connection = opened;
        AppLog.Write($"Keyboard connected over 2.4G, firmware {opened.Info.FirmwareVersion}, battery {opened.Info.BatteryLevel}%");
        DeviceInfo = opened.Info;
        State = KeyboardConnectionState.Connected;
        StatusText = $"Connected over 2.4G · firmware {opened.Info.FirmwareVersion}";
        OnPropertyChanged(nameof(Connection));
        Connected?.Invoke(opened);
    }

    private void DropConnection()
    {
        if (connection is null)
        {
            return;
        }

        AppLog.Write("Keyboard connection closed");
        connection.Dispose();
        connection = null;
        DeviceInfo = null;
        State = KeyboardConnectionState.Searching;
        StatusText = "Looking for the keyboard…";
        OnPropertyChanged(nameof(Connection));
        Disconnected?.Invoke();
    }

    private void SetState(KeyboardConnectionState newState, string text) =>
        Dispatcher.UIThread.Post(() =>
        {
            if (connection is null)
            {
                State = newState;
                StatusText = text;
            }
        });
}
