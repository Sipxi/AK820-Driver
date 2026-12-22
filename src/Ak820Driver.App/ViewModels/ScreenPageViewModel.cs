using System.ComponentModel;
using Ak820Driver.App.Services;
using Ak820Driver.App.Services.Screen;
using Ak820Driver.Core.Settings;
using Ak820Driver.Device.Commands;
using Ak820Driver.Imaging;
using Ak820Driver.Protocol.Screen;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace Ak820Driver.App.ViewModels;

/// <summary>
/// Picks a picture or GIF, shows how it will look on the keyboard screen and uploads it over the cable.
/// An upload replaces the stored picture; the old one cannot be read back.
/// </summary>
public sealed partial class ScreenPageViewModel : PageViewModel
{
    /// <summary>Frame limit the AK820 Pro reported on firmware 1.20, used until the cable tells the real one.</summary>
    private const int KnownMaxFrames = 132;

    /// <summary>Measured 2026-12-20 over the cable: about 105 ms per report, the last one about 700 ms.</summary>
    private static readonly TimeSpan TimePerReport = TimeSpan.FromMilliseconds(105);

    private static readonly TimeSpan FinalReportExtra = TimeSpan.FromMilliseconds(600);

    private CancellationTokenSource? loading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasImage), nameof(ImageSummary), nameof(UploadEstimate))]
    [NotifyCanExecuteChangedFor(nameof(UploadCommand))]
    private PreparedScreenImage? image;

    [ObservableProperty]
    private string fileName = "No picture chosen";

    [ObservableProperty]
    private ScreenFitOption selectedFit = ScreenFitOption.All[0];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    [NotifyCanExecuteChangedFor(nameof(UploadCommand))]
    private bool isLoading;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsIdle))]
    [NotifyCanExecuteChangedFor(nameof(UploadCommand))]
    private bool isUploading;

    [ObservableProperty]
    private double uploadPercent;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasUploadStatus))]
    private string uploadStatus = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasProblem))]
    private string problem = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanRestoreLastPicture))]
    [NotifyCanExecuteChangedFor(nameof(RestoreLastPictureCommand))]
    private string? lastPicturePath;

    private string? filePath;

    public ScreenPageViewModel(WiredScreenWatcher watcher, NowPlayingController nowPlaying, ScreenSettings settings)
        : base("Screen", "▣")
    {
        Watcher = watcher;
        NowPlaying = nowPlaying;
        lastPicturePath = settings.LastPicturePath;
        LastPictureFit = Enum.TryParse<ScreenFit>(settings.LastPictureFit, out var fit) ? fit : ScreenFit.Crop;
        watcher.PropertyChanged += OnWatcherChanged;
    }

    public NowPlayingController NowPlaying { get; }

    public IReadOnlyList<IntervalOption> IntervalOptions { get; } = ScreenSettings.IntervalChoices.Select(IntervalOption.FromSeconds).ToArray();

    public IntervalOption SelectedInterval
    {
        get => IntervalOptions.FirstOrDefault(option => option.Seconds == NowPlaying.IntervalSeconds) ?? IntervalOptions[0];
        set
        {
            if (value is not null && value.Seconds != NowPlaying.IntervalSeconds)
            {
                NowPlaying.IntervalSeconds = value.Seconds;
                OnPropertyChanged();
            }
        }
    }

    /// <summary>How the last uploaded picture was fitted, to upload it the same way again.</summary>
    public ScreenFit LastPictureFit { get; private set; }

    public bool CanRestoreLastPicture => LastPicturePath is not null;

    public WiredScreenWatcher Watcher { get; }

    public ScreenPreviewPlayer Preview { get; } = new();

    public IReadOnlyList<ScreenFitOption> FitOptions => ScreenFitOption.All;

    public bool HasImage => Image is not null;

    public bool IsIdle => !IsLoading && !IsUploading;

    public bool HasProblem => Problem.Length > 0;

    public bool HasUploadStatus => UploadStatus.Length > 0;

    public string ImageSummary => Image switch
    {
        null => "PNG, JPG, BMP, WebP or GIF. Animations play on the keyboard.",
        { IsAnimated: false } still => $"Picture {still.SourceWidth} × {still.SourceHeight}",
        var animation => DescribeAnimation(animation),
    };

    public string UploadEstimate => Image is null ? string.Empty : $"About {EstimateUploadTime(Image.Frames.Count).TotalSeconds:0} s over the cable.";

    private int MaxFrames => Watcher.Info?.MaxFrames ?? KnownMaxFrames;

    public override void OnShown() => Watcher.Start();

    public override void OnHidden() => Watcher.Stop();

    /// <summary>Loads a file the user picked. Never throws; problems show on the page.</summary>
    /// <param name="path">The picture file.</param>
    public async Task LoadFileAsync(string path)
    {
        filePath = path;
        FileName = Path.GetFileName(path);
        UploadStatus = string.Empty;
        await ReloadAsync();
    }

    partial void OnSelectedFitChanged(ScreenFitOption value) => _ = ReloadAsync();

    private static string DescribeAnimation(PreparedScreenImage animation)
    {
        var summary = $"Animation {animation.SourceWidth} × {animation.SourceHeight} · {animation.SourceFrameCount} frames · {animation.LoopDuration.TotalSeconds:0.0} s loop";
        return animation.Frames.Count == animation.SourceFrameCount
            ? summary
            : $"{summary} · sent as {animation.Frames.Count} frames";
    }

    private static TimeSpan EstimateUploadTime(int frameCount)
    {
        var contentLength = ScreenAnimationEncoder.HeaderLength + frameCount * ScreenAnimationEncoder.FrameLength;
        return TimePerReport * ScreenUploadFrames.CountReports(contentLength) + FinalReportExtra;
    }

    private async Task ReloadAsync()
    {
        if (filePath is not { } path || IsUploading)
        {
            return;
        }

        loading?.Cancel();
        using var thisLoad = new CancellationTokenSource();
        loading = thisLoad;
        IsLoading = true;
        Problem = string.Empty;
        try
        {
            var fit = SelectedFit.Fit;
            var maxFrames = MaxFrames;
            var loaded = await Task.Run(() => ScreenImageLoader.Load(path, fit, maxFrames, thisLoad.Token), thisLoad.Token);
            Image = loaded;
            Preview.Show(loaded);
        }
        catch (OperationCanceledException)
        {
            // A newer load replaced this one.
        }
        catch (Exception exception) when (exception is UnsupportedImageException or IOException or UnauthorizedAccessException)
        {
            Image = null;
            Preview.Show(null);
            Problem = exception.Message;
            AppLog.Write($"Screen picture {path} could not be loaded: {exception.Message}");
        }
        finally
        {
            if (ReferenceEquals(loading, thisLoad))
            {
                loading = null;
                IsLoading = false;
            }
        }
    }

    [RelayCommand(CanExecute = nameof(CanUpload))]
    private async Task UploadAsync()
    {
        if (Image is not { } upload || Watcher.Info is not { } screenInfo)
        {
            return;
        }

        IsUploading = true;
        UploadPercent = 0;
        UploadStatus = "Uploading… keep the cable in.";
        var progress = new Progress<double>(share => UploadPercent = share * 100);
        try
        {
            var reports = await Watcher.Screen.UploadAsync(upload.Frames, screenInfo, progress, CancellationToken.None);
            UploadPercent = 100;
            LastPictureFit = SelectedFit.Fit;
            LastPicturePath = filePath;
            UploadStatus = "Done. If the screen still shows the clock, press Fn + the knob and pick the picture: it is the first entry.";
            AppLog.Write($"Screen upload of {FileName}: {upload.Frames.Count} frames, {reports} reports");
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException or ArgumentException)
        {
            UploadStatus = $"The upload stopped at {UploadPercent:0}%: {exception.Message} The screen may show a broken picture until you upload again.";
            AppLog.Write($"Screen upload of {FileName} failed at {UploadPercent:0}%: {exception.Message}");
        }
        finally
        {
            IsUploading = false;
        }
    }

    /// <summary>Turns Now Playing off and uploads the picture the user uploaded last, the way it was fitted then.</summary>
    [RelayCommand(CanExecute = nameof(CanRestoreLastPicture))]
    private async Task RestoreLastPictureAsync()
    {
        if (LastPicturePath is not { } path)
        {
            return;
        }

        NowPlaying.IsEnabled = false;
        SelectedFit = FitOptions.First(option => option.Fit == LastPictureFit);
        await LoadFileAsync(path);
        if (UploadCommand.CanExecute(null))
        {
            await UploadCommand.ExecuteAsync(null);
        }
        else if (!HasProblem)
        {
            UploadStatus = "Your picture is loaded. Plug in the cable and press Upload to put it back.";
        }
    }

    private bool CanUpload() => Image is not null && Watcher.IsCableConnected && Watcher.Info is not null && !IsLoading && !IsUploading;

    private void OnWatcherChanged(object? sender, PropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.PropertyName is nameof(WiredScreenWatcher.IsCableConnected) or nameof(WiredScreenWatcher.Info))
        {
            UploadCommand.NotifyCanExecuteChanged();
        }

        if (eventArgs.PropertyName == nameof(WiredScreenWatcher.Info) && Image is { } current && Watcher.Info is { } info && current.Frames.Count > info.MaxFrames)
        {
            _ = ReloadAsync();
        }
    }
}
