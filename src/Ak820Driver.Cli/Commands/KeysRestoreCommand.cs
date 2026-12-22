using Ak820Driver.Device.Backup;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Logging;
using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Cli.Commands;

/// <summary>
/// Implements <c>ak820 keys restore BACKUP</c>: writes the key table saved in a backup file back to the
/// keyboard, after taking a fresh backup. Fn layer untouched.
/// </summary>
internal sealed class KeysRestoreCommand(ControlCollectionLocator locator, BackupStore store)
{
    public Task<int> ExecuteAsync(string backupPath, ConnectionTarget target, IPacketLog packetLog, TextWriter output, CancellationToken cancellationToken)
    {
        byte[] savedTable;
        try
        {
            var region = BackupStore.Load(backupPath).Regions.Single(candidate => candidate.Name == KeyboardMemoryRegions.KeyMatrix.Name);
            savedTable = Convert.FromHexString(region.DataHex.Replace(" ", string.Empty, StringComparison.Ordinal));
        }
        catch (Exception exception) when (exception is IOException or InvalidOperationException or FormatException or System.Text.Json.JsonException or UnauthorizedAccessException)
        {
            output.WriteLine($"Could not read the key table from {backupPath}: {exception.Message}");
            return Task.FromResult(1);
        }

        return KeyTableSession.RunAsync(locator, store, target, Protocol.Keys.KeyLayer.Normal, current =>
        {
            var changedSlots = Enumerable.Range(0, current.Length / 4).Count(slot => !current.AsSpan(slot * 4, 4).SequenceEqual(savedTable.AsSpan(slot * 4, 4)));
            output.WriteLine($"Restoring the key table from {Path.GetFileName(backupPath)}: {changedSlots} slot(s) differ from now.");
            return savedTable;
        }, packetLog, output, cancellationToken);
    }
}
