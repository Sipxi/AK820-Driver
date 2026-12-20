using Ak820Driver.Device.Backup;
using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Device.Tests.Backup;

public sealed class BackupStoreTests : IDisposable
{
    private readonly string backupDirectory = Path.Combine(Path.GetTempPath(), "ak820driver-tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public void Saved_backup_loads_back_unchanged()
    {
        var backup = SampleBackup();

        var path = new BackupStore(backupDirectory).Save(backup);
        var loaded = BackupStore.Load(path);

        Assert.Equal(backup.Regions, loaded.Regions);
        Assert.Equal(backup.LedEffect, loaded.LedEffect);
        Assert.Equal(backup.CreatedAt, loaded.CreatedAt);
        Assert.EndsWith("-880D.json", path, StringComparison.Ordinal);
    }

    [Fact]
    public void Existing_backup_is_never_overwritten()
    {
        var store = new BackupStore(backupDirectory);
        var backup = SampleBackup();
        store.Save(backup);

        Assert.Throws<IOException>(() => store.Save(backup));
    }

    public void Dispose()
    {
        if (Directory.Exists(backupDirectory))
        {
            Directory.Delete(backupDirectory, recursive: true);
        }
    }

    private static KeyboardBackup SampleBackup() => new(
        new DateTimeOffset(2026, 12, 19, 17, 30, 0, TimeSpan.FromHours(1)),
        "Wired",
        0x0C45,
        0x880D,
        "1.20",
        LedEffectCodec.Decode(new byte[LedEffectCodec.PayloadLength]),
        [new BackupRegion("led-effect", 0x13, 0, "00112233")],
        []);
}
