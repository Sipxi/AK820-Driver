using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Streaming;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ak820Driver.App.Services;

/// <summary>
/// Keeps the clock on the keyboard screen in step with the PC: sets it each time the keyboard connects
/// and on request. Runs on the UI thread.
/// </summary>
public sealed partial class ScreenClockController : ObservableObject
{
    private readonly KeyboardService keyboard;
    private readonly TimeProvider timeProvider;

    [ObservableProperty]
    private string statusText = "The screen clock is set when the keyboard connects.";

    public ScreenClockController(KeyboardService keyboard, TimeProvider timeProvider)
    {
        this.keyboard = keyboard;
        this.timeProvider = timeProvider;
        keyboard.Connected += connection => _ = SyncAsync(connection);
        keyboard.Disconnected += SyncNowCommand.NotifyCanExecuteChanged;
        keyboard.Connected += _ => SyncNowCommand.NotifyCanExecuteChanged();
    }

    [RelayCommand(CanExecute = nameof(CanSyncNow))]
    private Task SyncNowAsync() => keyboard.Connection is { } connection ? SyncAsync(connection) : Task.CompletedTask;

    private bool CanSyncNow() => keyboard.IsConnected;

    private async Task SyncAsync(LiveStreamConnection connection)
    {
        var localTime = timeProvider.GetLocalNow().DateTime;
        try
        {
            await new ScreenClockWriter(connection.Client).SetAsync(localTime, ScreenClockWriter.SingleAttempt, CancellationToken.None);
            StatusText = $"Screen clock set to {localTime:HH:mm}.";
            AppLog.Write($"Screen clock set to {localTime:yyyy-MM-dd HH:mm:ss}");
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or ObjectDisposedException)
        {
            StatusText = "The keyboard did not take the time. Try again in a moment.";
            AppLog.Write($"Screen clock sync failed: {exception.Message}");
        }
    }
}
