using Ak820Driver.Core.Media;
using Ak820Driver.Core.Settings;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Screen;
using Ak820Driver.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ak820Driver.App.Services.Screen;

/// <summary>
/// Shows the playing track on the keyboard screen. Every update rewrites the stored picture, so
/// <see cref="NowPlayingUpdateGate"/> keeps updates rare. Runs on the UI thread; drawing and the upload
/// run in the background.
/// </summary>
public sealed partial class NowPlayingController : ObservableObject
{
    private static readonly TimeSpan CheckInterval = TimeSpan.FromSeconds(1);

    private readonly WiredScreen screen;
    private readonly KeyboardService keyboard;
    private readonly MediaSessionReader mediaSession;
    private readonly TimeProvider timeProvider;
    private readonly NowPlayingUpdateGate gate;
    private readonly DispatcherTimer timer;
    private DateOnly uploadsDay;
    private bool isBusy;

    [ObservableProperty]
    private bool isEnabled;

    [ObservableProperty]
    private int intervalSeconds;

    [ObservableProperty]
    private string statusText = "Off.";

    [ObservableProperty]
    private string trackText = string.Empty;

    [ObservableProperty]
    private int uploadsToday;

    public NowPlayingController(WiredScreen screen, KeyboardService keyboard, MediaSessionReader mediaSession, TimeProvider timeProvider, ScreenSettings settings)
    {
        this.screen = screen;
        this.keyboard = keyboard;
        this.mediaSession = mediaSession;
        this.timeProvider = timeProvider;
        intervalSeconds = ScreenSettings.IntervalChoices.Contains(settings.NowPlayingIntervalSeconds)
            ? settings.NowPlayingIntervalSeconds
            : ScreenSettings.Default.NowPlayingIntervalSeconds;
        gate = new NowPlayingUpdateGate(TimeSpan.FromSeconds(intervalSeconds));
        timer = new DispatcherTimer(CheckInterval, DispatcherPriority.Background, async (_, _) => await CheckAsync());
        timer.Stop();
        IsEnabled = settings.NowPlayingEnabled;
    }

    /// <summary>The last picture sent, as the keyboard shows it.</summary>
    public ScreenPreviewPlayer Preview { get; } = new();

    partial void OnIsEnabledChanged(bool value)
    {
        timer.IsEnabled = value;
        StatusText = value ? "Waiting for a track…" : "Off.";
        AppLog.Write(value ? "Now Playing on" : "Now Playing off");
    }

    partial void OnIntervalSecondsChanged(int value) => gate.MinimumInterval = TimeSpan.FromSeconds(value);

    private async Task CheckAsync()
    {
        if (isBusy)
        {
            return;
        }

        isBusy = true;
        try
        {
            var track = await mediaSession.ReadTrackAsync();
            TrackText = track is null ? "Nothing is playing." : $"{track.Title}{(track.Artist.Length > 0 ? " — " + track.Artist : string.Empty)}{(track.IsPlaying ? string.Empty : " (paused)")}";
            if (IsEnabled && gate.ShouldSend(track, timeProvider.GetUtcNow()))
            {
                await SendAsync();
            }
        }
        finally
        {
            isBusy = false;
        }
    }

    private async Task SendAsync()
    {
        if (!await Task.Run(screen.IsAttached))
        {
            gate.Forget();
            StatusText = "Plug the keyboard in by cable to show the track; the screen takes pictures only over USB.";
            return;
        }

        if (await mediaSession.ReadWithCoverAsync() is not { } snapshot)
        {
            gate.Forget();
            return;
        }

        try
        {
            var frame = await Task.Run(() => Render(snapshot));
            Preview.Show(new PreparedScreenImage([frame], 1, Protocol.Screen.ScreenGeometry.Width, Protocol.Screen.ScreenGeometry.Height));
            var info = await ReadScreenInfoAsync();
            await screen.UploadAsync([frame], info, progress: null, CancellationToken.None);
            CountUpload();
            StatusText = $"Shown on the keyboard at {timeProvider.GetLocalNow():HH:mm}.";
            AppLog.Write($"Now Playing upload: {snapshot.Track.Title} — {snapshot.Track.Artist}, cover {(snapshot.Cover is null ? "none" : "yes")}, {UploadsToday} today");
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            gate.Forget();
            StatusText = $"Could not update the screen: {exception.Message}";
            AppLog.Write($"Now Playing upload failed: {exception.Message}");
        }
    }

    private static Protocol.Screen.ScreenFrame Render(MediaSnapshot snapshot)
    {
        using var cover = snapshot.Cover is null ? null : new MemoryStream(snapshot.Cover);
        return NowPlayingScreen.Render(snapshot.Track.Title, snapshot.Track.Artist, cover);
    }

    private async Task<WiredScreenInfo> ReadScreenInfoAsync() =>
        keyboard.Connection is { Target: ConnectionTarget.Wired } cableConnection
            ? WiredScreenInfo.FromDeviceInfo(cableConnection.Info)
            : await screen.ReadInfoAsync(CancellationToken.None);

    private void CountUpload()
    {
        var today = DateOnly.FromDateTime(timeProvider.GetLocalNow().DateTime);
        if (today != uploadsDay)
        {
            uploadsDay = today;
            UploadsToday = 0;
        }

        UploadsToday++;
    }
}
