using Ak820Driver.Device.Backup;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Streaming;
using CommunityToolkit.Mvvm.ComponentModel;

namespace Ak820Driver.App.Services;

/// <summary>
/// The full backup taken before the first write of this app session, shared by every page that writes
/// stored settings, so "undo this session" means the state the keyboard had when the app started changing it.
/// Lives on the UI thread.
/// </summary>
public sealed partial class SessionBackup(BackupStore backupStore) : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Exists))]
    private KeyboardBackup? backup;

    /// <summary>True once the backup was taken.</summary>
    public bool Exists => Backup is not null;

    /// <summary>Takes the backup if this session has none yet, and saves it to disk.</summary>
    /// <param name="connection">The open connection.</param>
    /// <returns>The session's backup.</returns>
    /// <exception cref="DeviceTimeoutException">The keyboard did not answer.</exception>
    public async Task<KeyboardBackup> EnsureAsync(LiveStreamConnection connection)
    {
        if (Backup is { } existing)
        {
            return existing;
        }

        var source = new BackupSource(connection.Target == ConnectionTarget.Wired ? "Wired" : "Dongle", connection.ControlCollection.VendorId, connection.ControlCollection.ProductId);
        var taken = await new KeyboardBackupReader(new KeyboardQueries(connection.Client), ResponsePolicy.Default).ReadAsync(source, CancellationToken.None);
        var path = await Task.Run(() => backupStore.Save(taken));
        AppLog.Write($"Session backup saved to {path}");
        Backup = taken;
        return taken;
    }

    /// <summary>The bytes of one region of the backup.</summary>
    /// <param name="regionName">The region name.</param>
    /// <returns>The region data.</returns>
    public byte[] Region(string regionName)
    {
        var region = (Backup ?? throw new InvalidOperationException("No session backup yet.")).Regions.First(candidate => candidate.Name == regionName);
        return Convert.FromHexString(region.DataHex.Replace(" ", string.Empty, StringComparison.Ordinal));
    }
}
