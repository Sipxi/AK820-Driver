using Ak820Driver.Core.Lighting;
using Ak820Driver.Device.Backup;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Streaming;
using Ak820Driver.Protocol.Commands;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ak820Driver.App.Services;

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
    private readonly DispatcherTimer customColorsTimer;
    private LedEffect? storedEffect;
    private RgbColor[] customColors = new RgbColor[CustomLedDataCodec.SlotCount];
    private RgbColor[] storedCustomColors = new RgbColor[CustomLedDataCodec.SlotCount];
    private KeyboardBackup? sessionBackup;
    private bool isLoading;
    private bool strokeErases;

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
        customColorsTimer = new DispatcherTimer(WriteDelay, DispatcherPriority.Background, async (_, _) => await WriteCustomColorsAsync());
        customColorsTimer.Stop();
        keyboard.Connected += connection => _ = LoadAsync(connection);
        keyboard.Disconnected += () =>
        {
            writeTimer.Stop();
            customColorsTimer.Stop();
            IsReady = false;
            StatusText = string.Empty;
        };
    }

    /// <summary>Raised when the per-key colors change, on the UI thread.</summary>
    public event Action? CustomColorsChanged;

    public IReadOnlyList<LightingMode> Modes => LightingModeCatalog.Modes;

    /// <summary>Per-key colors of mode 128, indexed by LED index.</summary>
    public IReadOnlyList<RgbColor> CustomColors => customColors;

    /// <summary>
    /// Paints one key of a brush stroke. A stroke that starts on a lit key erases (turns keys off);
    /// one that starts on an unlit key paints them in the current color.
    /// </summary>
    /// <param name="ledIndex">The key's LED index.</param>
    /// <param name="startsStroke">The key is under the initial click.</param>
    public void PaintStroke(int ledIndex, bool startsStroke)
    {
        if (ledIndex is < 0 or >= CustomLedDataCodec.SlotCount)
        {
            return;
        }

        if (startsStroke)
        {
            strokeErases = customColors[ledIndex] != RgbColor.Black;
        }

        var newColor = strokeErases ? RgbColor.Black : Color;
        if (customColors[ledIndex] == newColor)
        {
            return;
        }

        customColors[ledIndex] = newColor;
        OnCustomColorsEdited();
    }

    /// <summary>Paints the given keys with the current color.</summary>
    /// <param name="ledIndexes">LED indexes of the keys.</param>
    public void FillKeys(IEnumerable<int> ledIndexes)
    {
        foreach (var ledIndex in ledIndexes)
        {
            customColors[ledIndex] = Color;
        }

        OnCustomColorsEdited();
    }

    /// <summary>Turns every key's custom color off.</summary>
    public void ClearKeys()
    {
        customColors = new RgbColor[CustomLedDataCodec.SlotCount];
        OnCustomColorsEdited();
    }

    /// <summary>Writes the effect from the backup taken before this session's first change.</summary>
    public async Task RestoreAsync()
    {
        if (sessionBackup is null || keyboard.Connection is not { } connection)
        {
            return;
        }

        writeTimer.Stop();
        customColorsTimer.Stop();
        var customRegion = sessionBackup.Regions.First(candidate => candidate.Name == KeyboardMemoryRegions.CustomLedData.Name);
        customColors = CustomLedDataCodec.Decode(Convert.FromHexString(customRegion.DataHex));
        await WriteCustomColorsAsync();
        var effectRegion = sessionBackup.Regions.First(candidate => candidate.Name == KeyboardMemoryRegions.LedEffect.Name);
        await WriteAsync(connection, LedEffectCodec.Decode(Convert.FromHexString(effectRegion.DataHex)), "Restored the lighting from before this session.");
        ShowEffect(storedEffect!);
        CustomColorsChanged?.Invoke();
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
            storedCustomColors = await CustomColorWriter(connection).ReadAsync(CancellationToken.None);
            customColors = (RgbColor[])storedCustomColors.Clone();
            CustomColorsChanged?.Invoke();
            IsReady = true;
            StatusText = string.Empty;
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
            ColorMode = IsRainbow && SelectedMode.UsesColor ? LightingModeCatalog.RainbowColorMode : LightingModeCatalog.SingleColorMode,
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

    private void OnCustomColorsEdited()
    {
        CustomColorsChanged?.Invoke();
        if (!IsReady)
        {
            return;
        }

        if (SelectedMode.Id != LightingModeCatalog.CustomModeId)
        {
            SelectedMode = LightingModeCatalog.Find(LightingModeCatalog.CustomModeId)!;
        }

        customColorsTimer.Stop();
        customColorsTimer.Start();
    }

    private async Task WriteCustomColorsAsync()
    {
        customColorsTimer.Stop();
        if (keyboard.Connection is not { } connection || customColors.SequenceEqual(storedCustomColors))
        {
            return;
        }

        try
        {
            await EnsureSessionBackupAsync(connection);
            storedCustomColors = await CustomColorWriter(connection).WriteAndReadBackAsync(customColors, CancellationToken.None);
            StatusText = storedCustomColors.SequenceEqual(customColors)
                ? "Key colors saved to the keyboard."
                : "The keyboard stored different key colors; showing what it reports.";
            customColors = (RgbColor[])storedCustomColors.Clone();
            CustomColorsChanged?.Invoke();
            if (storedEffect is not null)
            {
                music.UpdateRestingLighting(storedEffect, storedCustomColors);
            }
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            StatusText = $"Could not save: {exception.Message}";
            keyboard.ReportConnectionLost();
        }
    }

    private static CustomLedDataWriter CustomColorWriter(LiveStreamConnection connection) =>
        new(connection.Client, new KeyboardQueries(connection.Client));

    private async Task EnsureSessionBackupAsync(LiveStreamConnection connection)
    {
        if (sessionBackup is not null)
        {
            return;
        }

        StatusText = "Backing up the keyboard before the first change…";
        sessionBackup = await TakeBackupAsync(connection);
        CanRestore = true;
    }

    private async Task WriteAsync(LiveStreamConnection connection, LedEffect effect, string successText)
    {
        try
        {
            await EnsureSessionBackupAsync(connection);

            var readBack = await new LedEffectWriter(connection.Client, new KeyboardQueries(connection.Client))
                .WriteAndReadBackAsync(effect, ResponsePolicy.Default, CancellationToken.None);
            storedEffect = readBack;
            music.UpdateRestingLighting(readBack, storedCustomColors);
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
        var source = new BackupSource(connection.Target == ConnectionTarget.Wired ? "Wired" : "Dongle", connection.ControlCollection.VendorId, connection.ControlCollection.ProductId);
        var backup = await new KeyboardBackupReader(new KeyboardQueries(connection.Client), ResponsePolicy.Default)
            .ReadAsync(source, CancellationToken.None);
        await Task.Run(() => backupStore.Save(backup));
        return backup;
    }
}
