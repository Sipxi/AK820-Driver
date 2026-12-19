using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using KeyPulse.Core.Lighting;
using KeyPulse.Device.Backup;
using KeyPulse.Device.Commands;
using KeyPulse.Device.Streaming;
using KeyPulse.Protocol.Commands;

namespace KeyPulse.App.Services;

/// <summary>
/// Edits the keyboard's own stored lighting effect. Reads it on connect, saves a full backup before
/// the first write of the session, writes changes shortly after the user stops adjusting (each write
/// goes to the keyboard's flash), and can restore the effect from that backup. Lives on the UI thread.
/// </summary>
public sealed partial class LightingController : ObservableObject
{
    private static readonly TimeSpan WriteDelay = TimeSpan.FromMilliseconds(400);

    private readonly KeyboardService keyboard;
    private readonly MusicController music;
    private readonly BackupStore backupStore;
    private readonly DispatcherTimer writeTimer;
    private LedEffect? storedEffect;
    private KeyboardBackup? sessionBackup;
    private bool isLoading;

    [ObservableProperty]
    private LightingMode selectedMode = LightingModeCatalog.Modes[1];

    [ObservableProperty]
    private RgbColor color = new(0xFF, 0x4D, 0x00);

    [ObservableProperty]
    private bool isRainbow;

    [ObservableProperty]
    private double brightness = 6;

    [ObservableProperty]
    private double speed = 3;

    [ObservableProperty]
    private byte direction;

    [ObservableProperty]
    private bool isReady;

    [ObservableProperty]
    private string statusText = string.Empty;

    [ObservableProperty]
    private bool canRestore;

    public LightingController(KeyboardService keyboard, MusicController music, BackupStore backupStore)
    {
        this.keyboard = keyboard;
        this.music = music;
        this.backupStore = backupStore;
        writeTimer = new DispatcherTimer(WriteDelay, DispatcherPriority.Background, async (_, _) => await WritePendingAsync());
        writeTimer.Stop();
        keyboard.Connected += connection => _ = LoadAsync(connection);
        keyboard.Disconnected += () =>
        {
            writeTimer.Stop();
            IsReady = false;
            StatusText = string.Empty;
        };
    }

    public IReadOnlyList<LightingMode> Modes => LightingModeCatalog.Modes;

    /// <summary>Writes the effect from the backup taken before this session's first change.</summary>
    public async Task RestoreAsync()
    {
        if (sessionBackup is null || keyboard.Connection is not { } connection)
        {
            return;
        }

        writeTimer.Stop();
        var region = sessionBackup.Regions.First(candidate => candidate.Name == KeyboardMemoryRegions.LedEffect.Name);
        await WriteAsync(connection, LedEffectCodec.Decode(Convert.FromHexString(region.DataHex)), "Restored the lighting from before this session.");
        ShowEffect(storedEffect!);
    }

    partial void OnSelectedModeChanged(LightingMode value) => ScheduleWrite();

    partial void OnColorChanged(RgbColor value) => ScheduleWrite();

    partial void OnIsRainbowChanged(bool value) => ScheduleWrite();

    partial void OnBrightnessChanged(double value) => ScheduleWrite();

    partial void OnSpeedChanged(double value) => ScheduleWrite();

    partial void OnDirectionChanged(byte value) => ScheduleWrite();

    private async Task LoadAsync(LiveStreamConnection connection)
    {
        try
        {
            ShowEffect(await connection.ReadStoredEffectAsync(CancellationToken.None));
            IsReady = true;
            StatusText = storedEffect!.Mode == LightingModeCatalog.CustomModeId
                ? "The keyboard shows per-key custom colors. Picking a mode replaces them."
                : string.Empty;
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException)
        {
            keyboard.ReportConnectionLost();
        }
    }

    private void ShowEffect(LedEffect effect)
    {
        isLoading = true;
        storedEffect = effect;
        SelectedMode = LightingModeCatalog.Find(effect.Mode) ?? LightingModeCatalog.Modes[1];
        Color = new RgbColor(effect.Red, effect.Green, effect.Blue);
        IsRainbow = effect.ColorMode == LightingModeCatalog.RainbowColorMode;
        Brightness = Math.Clamp((int)effect.Brightness, 1, 6);
        Speed = Math.Clamp((int)effect.Speed, 1, 6);
        Direction = effect.Direction;
        isLoading = false;
    }

    private void ScheduleWrite()
    {
        if (isLoading || !IsReady)
        {
            return;
        }

        writeTimer.Stop();
        writeTimer.Start();
    }

    private async Task WritePendingAsync()
    {
        writeTimer.Stop();
        if (storedEffect is null || keyboard.Connection is not { } connection)
        {
            return;
        }

        var wanted = storedEffect with
        {
            Mode = SelectedMode.Id,
            Red = Color.Red,
            Green = Color.Green,
            Blue = Color.Blue,
            ColorMode = IsRainbow ? LightingModeCatalog.RainbowColorMode : LightingModeCatalog.SingleColorMode,
            Brightness = (byte)Math.Round(Brightness),
            Speed = (byte)Math.Round(Speed),
            Direction = Direction,
        };
        if (wanted.WithoutStorageMarkers() == storedEffect.WithoutStorageMarkers())
        {
            return;
        }

        await WriteAsync(connection, wanted, "Saved to the keyboard.");
    }

    private async Task WriteAsync(LiveStreamConnection connection, LedEffect effect, string successText)
    {
        try
        {
            if (sessionBackup is null)
            {
                StatusText = "Backing up the keyboard before the first change…";
                sessionBackup = await TakeBackupAsync(connection);
                CanRestore = true;
            }

            var readBack = await new LedEffectWriter(connection.Client, new KeyboardQueries(connection.Client))
                .WriteAndReadBackAsync(effect, ResponsePolicy.Default, CancellationToken.None);
            storedEffect = readBack;
            music.UpdateRestingLighting(readBack);
            StatusText = readBack.WithoutStorageMarkers() == effect.WithoutStorageMarkers()
                ? successText
                : "The keyboard stored something different; showing what it reports.";
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            StatusText = $"Could not save: {exception.Message}";
            keyboard.ReportConnectionLost();
        }
    }

    private async Task<KeyboardBackup> TakeBackupAsync(LiveStreamConnection connection)
    {
        var source = new BackupSource("Dongle", connection.ControlCollection.VendorId, connection.ControlCollection.ProductId);
        var backup = await new KeyboardBackupReader(new KeyboardQueries(connection.Client), ResponsePolicy.Default)
            .ReadAsync(source, CancellationToken.None);
        await Task.Run(() => backupStore.Save(backup));
        return backup;
    }
}
