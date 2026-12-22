using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Device.Streaming;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Commands;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ak820Driver.App.Services;

/// <summary>
/// Keeps a connection to the keyboard in the background: prefers the cable, falls back to the dongle,
/// switches when the cable is plugged in or pulled, and reconnects. Properties change on the UI thread.
/// </summary>
public sealed partial class KeyboardService : ObservableObject, IDisposable
{
    private static readonly TimeSpan SearchInterval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan AsleepRetryInterval = TimeSpan.FromSeconds(10);

    /// <summary>Right after connecting the keyboard sometimes reports 0 % battery; ask again soon after.</summary>
    private static readonly TimeSpan FirstInfoRefresh = TimeSpan.FromSeconds(5);

    /// <summary>The battery drains and charges while the app runs; device info is read again this often.</summary>
    private static readonly TimeSpan InfoRefreshInterval = TimeSpan.FromMinutes(1);

    private static readonly ResponsePolicy InfoRefreshPolicy = ResponsePolicy.Default with { MaxRetries = 0 };

    private readonly ControlCollectionLocator locator;
    private readonly ConnectionChoice choice;
    private readonly IHidTransportOpener opener = new GuardedHidTransportOpener(NullPacketLog.Instance);
    private readonly CancellationTokenSource stop = new();
    private LiveStreamConnection? connection;
    private DateTimeOffset nextInfoRefresh;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsConnected))]
    private KeyboardConnectionState state = KeyboardConnectionState.Searching;

    [ObservableProperty]
    private string statusText = "Looking for the keyboard…";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(BatteryText))]
    private DeviceInfo? deviceInfo;

    public KeyboardService(ControlCollectionLocator locator)
    {
        this.locator = locator;
        choice = new ConnectionChoice(locator);
        _ = Task.Run(() => WatchAsync(stop.Token));
    }

    /// <summary>Raised on the UI thread when a stream connection opens.</summary>
    public event Action<LiveStreamConnection>? Connected;

    /// <summary>Raised on the UI thread when the stream connection is gone.</summary>
    public event Action? Disconnected;

    public bool IsConnected => State == KeyboardConnectionState.Connected;

    /// <summary>
    /// Battery level for display. A running keyboard is never at 0 %, so 0 means it was not reported:
    /// over the cable the firmware stops reporting it while charging (seen 2026-12-22).
    /// </summary>
    public string BatteryText => DeviceInfo switch
    {
        null => string.Empty,
        { BatteryLevel: 0 } when connection?.Target == ConnectionTarget.Wired => "Charging, level not reported",
        { BatteryLevel: 0 } => "Not reported yet",
        var info => $"{info.BatteryLevel}%",
    };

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
            var wait = connection is null ? await TryConnectAsync(cancellationToken) : await CheckConnectionAsync(cancellationToken);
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
        var attached = choice.AttachedInOrder();
        if (attached.Count == 0)
        {
            SetState(KeyboardConnectionState.Searching, "Looking for the keyboard…");
            return SearchInterval;
        }

        string? unsupportedReason = null;
        foreach (var target in attached)
        {
            try
            {
                var result = await LiveStreamConnection.TryOpenAsync(target, locator, opener, StreamPermissions.DesktopApp, cancellationToken);
                if (result.Connection is { } opened)
                {
                    Dispatcher.UIThread.Post(() => OnOpened(opened));
                    return SearchInterval;
                }

                unsupportedReason ??= result.FailureReason;
            }
            catch (Exception exception) when (exception is DeviceTimeoutException or IOException)
            {
                AppLog.Write($"No answer over {Describe(target)}: {exception.Message}");
            }
        }

        if (unsupportedReason is not null)
        {
            SetState(KeyboardConnectionState.Unsupported, unsupportedReason);
        }
        else
        {
            SetState(KeyboardConnectionState.Asleep, attached[0] == ConnectionTarget.Wired
                ? "Cable found, but the keyboard did not answer. Trying again…"
                : "Dongle found, keyboard is asleep. Press any key.");
        }

        return AsleepRetryInterval;
    }

    private async Task<TimeSpan> CheckConnectionAsync(CancellationToken cancellationToken)
    {
        if (connection is not { } current)
        {
            return SearchInterval;
        }

        if (!choice.ShouldKeep(current.Target))
        {
            Dispatcher.UIThread.Post(DropConnection);
        }
        else if (DateTimeOffset.UtcNow >= nextInfoRefresh)
        {
            nextInfoRefresh = DateTimeOffset.UtcNow + InfoRefreshInterval;
            await RefreshInfoAsync(current, cancellationToken);
        }

        return SearchInterval;
    }

    /// <summary>Reads device info again for the battery level. A missed answer is not a lost connection; the streams decide that.</summary>
    private async Task RefreshInfoAsync(LiveStreamConnection current, CancellationToken cancellationToken)
    {
        try
        {
            var info = (await new KeyboardQueries(current.Client).GetDeviceInfoAsync(InfoRefreshPolicy, cancellationToken)).Info;
            Dispatcher.UIThread.Post(() =>
            {
                if (connection == current)
                {
                    DeviceInfo = info;
                }
            });
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or ObjectDisposedException or InvalidDataException)
        {
            AppLog.Write($"Device info refresh failed: {exception.Message}");
        }
    }

    private static string Describe(ConnectionTarget target) => target == ConnectionTarget.Wired ? "cable" : "2.4G";

    private void OnOpened(LiveStreamConnection opened)
    {
        connection = opened;
        nextInfoRefresh = DateTimeOffset.UtcNow + FirstInfoRefresh;
        AppLog.Write($"Keyboard connected over {Describe(opened.Target)}, firmware {opened.Info.FirmwareVersion}, battery {opened.Info.BatteryLevel}%");
        DeviceInfo = opened.Info;
        State = KeyboardConnectionState.Connected;
        StatusText = opened.Target == ConnectionTarget.Wired
            ? $"Connected by cable · firmware {opened.Info.FirmwareVersion}"
            : $"Connected over 2.4G · firmware {opened.Info.FirmwareVersion}";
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
