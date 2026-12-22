using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Streaming;
using Ak820Driver.Protocol.Safety;
using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Keys;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ak820Driver.App.Services;

/// <summary>
/// Remaps keys on the key table and the Fn layer. Reads both tables and the factory Fn layer on connect,
/// keeps edits in a <see cref="KeyMapDraft"/> until the user confirms, then backs up (once per session),
/// writes each changed table whole and checks the read-back. Lives on the UI thread.
/// </summary>
public sealed partial class KeysController : ObservableObject
{
    private readonly KeyboardService keyboard;
    private readonly SessionBackup sessionBackup;

    [ObservableProperty]
    private KeyMapDraft? draft;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string statusText = "Waiting for the keyboard…";

    public KeysController(KeyboardService keyboard, SessionBackup sessionBackup)
    {
        this.keyboard = keyboard;
        this.sessionBackup = sessionBackup;
        sessionBackup.PropertyChanged += (_, _) => OnPropertyChanged(nameof(CanUndoSession));
        keyboard.Connected += connection => _ = LoadAsync(connection);
        keyboard.Disconnected += () =>
        {
            Draft = null;
            StatusText = "Waiting for the keyboard…";
        };
    }

    /// <summary>Raised after the draft changed, so the page can redraw.</summary>
    public event Action? DraftChanged;

    /// <summary>True once this session has a backup to go back to.</summary>
    public bool CanUndoSession => sessionBackup.Exists;

    /// <summary>Tells listeners that the draft was edited.</summary>
    public void NotifyDraftEdited() => DraftChanged?.Invoke();

    /// <summary>Writes every pending change. Called only after the user confirmed the list of changes.</summary>
    public async Task SaveAsync()
    {
        if (Draft is not { HasChanges: true } current || keyboard.Connection is not { } connection || IsBusy)
        {
            return;
        }

        IsBusy = true;
        try
        {
            if (!sessionBackup.Exists)
            {
                StatusText = "Backing up the keyboard before the first change…";
            }

            await sessionBackup.EnsureAsync(connection);
            var changeCount = current.Changes.Count;
            foreach (var layer in new[] { KeyLayer.Normal, KeyLayer.Fn }.Where(current.HasChangesIn))
            {
                await WriteLayerAsync(connection, current, layer);
            }

            StatusText = $"Saved {changeCount} change(s) to the keyboard.";
            AppLog.Write($"Keys saved: {changeCount} change(s)");
        }
        catch (Exception exception) when (exception is UnsafePacketException or DeviceTimeoutException or IOException or InvalidDataException or InvalidOperationException)
        {
            StatusText = $"Could not save: {exception.Message} Reconnecting to show what the keyboard holds.";
            AppLog.Write($"Keys save failed: {exception.Message}");
            keyboard.ReportConnectionLost();
        }
        finally
        {
            IsBusy = false;
            DraftChanged?.Invoke();
        }
    }

    /// <summary>Puts both tables from the session backup into the draft; the user then saves them.</summary>
    public void LoadSessionBackupIntoDraft()
    {
        if (Draft is not { } current || !sessionBackup.Exists)
        {
            return;
        }

        current.LoadPending(KeyLayer.Normal, sessionBackup.Region(KeyboardMemoryRegions.KeyMatrix.Name));
        current.LoadPending(KeyLayer.Fn, sessionBackup.Region(KeyboardMemoryRegions.FnKeyMatrix.Name));
        StatusText = "The keys from before this session are ready to save.";
        DraftChanged?.Invoke();
    }

    private static async Task WriteLayerAsync(LiveStreamConnection connection, KeyMapDraft current, KeyLayer layer)
    {
        var writer = new KeyTableWriter(connection.Client, new KeyboardQueries(connection.Client), layer);
        var wanted = current.PendingTable(layer);
        var readBack = await writer.WriteAndReadBackAsync(current.StoredTable(layer), wanted, CancellationToken.None);
        current.Accept(layer, readBack);
        if (!readBack.AsSpan().SequenceEqual(wanted))
        {
            throw new InvalidDataException($"The keyboard stored a different {(layer == KeyLayer.Fn ? "Fn layer" : "key table")} than was written.");
        }
    }

    private async Task LoadAsync(LiveStreamConnection connection)
    {
        try
        {
            var queries = new KeyboardQueries(connection.Client);
            var keyTable = await queries.ReadRegionAsync(KeyboardMemoryRegions.KeyMatrix, ResponsePolicy.Default, CancellationToken.None);
            var fnLayer = await queries.ReadRegionAsync(KeyboardMemoryRegions.FnKeyMatrix, ResponsePolicy.Default, CancellationToken.None);
            var factoryFn = await queries.ReadRegionAsync(KeyboardMemoryRegions.DefaultFnKeyMatrix, ResponsePolicy.Default, CancellationToken.None);
            if (keyboard.Connection != connection)
            {
                return;
            }

            Draft = new KeyMapDraft(keyTable, fnLayer, factoryFn);
            StatusText = "Click a key to change what it does.";
            DraftChanged?.Invoke();
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            StatusText = $"Could not read the keys: {exception.Message}";
            AppLog.Write($"Keys could not be read: {exception.Message}");
        }
    }
}
