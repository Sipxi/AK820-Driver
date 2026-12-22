using Ak820Driver.Core.Settings;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Streaming;
using Ak820Driver.Protocol.Safety;
using Ak820Driver.Protocol.Macros;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ak820Driver.App.Services;

/// <summary>
/// Edits the stored macros. Reads them on connect, keeps edits in a <see cref="MacroDraft"/> until the user
/// confirms, then backs up (once per session), writes every macro at once and checks the read-back. Macro
/// names live in the app's settings. Lives on the UI thread.
/// </summary>
public sealed partial class MacrosController : ObservableObject
{
    private readonly KeyboardService keyboard;
    private readonly SessionBackup sessionBackup;
    private readonly Dictionary<int, string> names;

    [ObservableProperty]
    private MacroDraft? draft;

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private string statusText = "Waiting for the keyboard…";

    public MacrosController(KeyboardService keyboard, SessionBackup sessionBackup, MacroSettings settings)
    {
        this.keyboard = keyboard;
        this.sessionBackup = sessionBackup;
        names = new Dictionary<int, string>(settings.Names);
        keyboard.Connected += connection => _ = LoadAsync(connection);
        keyboard.Disconnected += () =>
        {
            Draft = null;
            StatusText = "Waiting for the keyboard…";
        };
    }

    /// <summary>Raised after the draft or a name changed.</summary>
    public event Action? Changed;

    /// <summary>The names to save in the settings.</summary>
    public MacroSettings Settings => new(new Dictionary<int, string>(names));

    /// <summary>The name of a macro: the user's, or "Macro N" counting from 1 like the official driver.</summary>
    public string NameOf(int id) => names.TryGetValue(id, out var name) && name.Length > 0 ? name : $"Macro {id + 1}";

    /// <summary>Renames a macro; an empty name brings back the default.</summary>
    public void Rename(int id, string name)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0)
        {
            names.Remove(id);
        }
        else
        {
            names[id] = trimmed;
        }

        OnPropertyChanged(nameof(Settings));
        Changed?.Invoke();
    }

    /// <summary>Tells listeners that the draft was edited.</summary>
    public void NotifyEdited() => Changed?.Invoke();

    /// <summary>Writes the draft. Called only after the user confirmed.</summary>
    public async Task SaveAsync()
    {
        if (Draft is not { HasChanges: true, Fits: true } current || keyboard.Connection is not { } connection || IsBusy)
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
            var wanted = current.Macros;
            var readBack = await new MacroWriter(connection.Client, new KeyboardQueries(connection.Client)).WriteAndReadBackAsync(wanted, CancellationToken.None);
            current.Accept(readBack);
            ForgetNamesOfMissingMacros(readBack);
            if (!SameStorage(wanted, readBack))
            {
                throw new InvalidDataException("The keyboard stored different macros than were written.");
            }

            StatusText = $"Saved {readBack.Count} macro(s), {current.BytesUsed} of {current.BytesAvailable} bytes.";
            AppLog.Write($"Macros saved: {readBack.Count}, {current.BytesUsed} bytes");
        }
        catch (Exception exception) when (exception is UnsafePacketException or DeviceTimeoutException or IOException or InvalidDataException or ArgumentException)
        {
            StatusText = $"Could not save: {exception.Message} Reconnecting to show what the keyboard holds.";
            AppLog.Write($"Macros save failed: {exception.Message}");
            keyboard.ReportConnectionLost();
        }
        finally
        {
            IsBusy = false;
            Changed?.Invoke();
        }
    }

    private static bool SameStorage(IReadOnlyList<Macro> wanted, IReadOnlyList<Macro> readBack)
    {
        var before = MacroStorageCodec.Encode(wanted);
        var after = MacroStorageCodec.Encode(readBack);
        return before.Index.AsSpan().SequenceEqual(after.Index) && before.Blocks.AsSpan().SequenceEqual(after.Blocks);
    }

    private void ForgetNamesOfMissingMacros(IReadOnlyList<Macro> stored)
    {
        foreach (var id in names.Keys.Where(id => stored.All(macro => macro.Id != id)).ToArray())
        {
            names.Remove(id);
        }

        OnPropertyChanged(nameof(Settings));
    }

    private async Task LoadAsync(LiveStreamConnection connection)
    {
        try
        {
            var macros = await new MacroReader(new KeyboardQueries(connection.Client)).ReadAsync(CancellationToken.None);
            if (keyboard.Connection != connection)
            {
                return;
            }

            Draft = new MacroDraft(macros);
            StatusText = $"{macros.Count} macro(s), {Draft.BytesUsed} of {Draft.BytesAvailable} bytes used.";
            Changed?.Invoke();
        }
        catch (Exception exception) when (exception is DeviceTimeoutException or IOException or InvalidDataException)
        {
            StatusText = $"Could not read the macros: {exception.Message}";
            AppLog.Write($"Macros could not be read: {exception.Message}");
        }
    }
}
