using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Ak820Driver.Device.Backup;

/// <summary>Saves backups as timestamped JSON files.</summary>
public sealed class BackupStore(string backupDirectory)
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never,
    };

    /// <summary>Writes the backup to a new file; never overwrites an existing one.</summary>
    /// <param name="backup">The backup to save.</param>
    /// <returns>Full path of the written file.</returns>
    public string Save(KeyboardBackup backup)
    {
        ArgumentNullException.ThrowIfNull(backup);
        Directory.CreateDirectory(backupDirectory);
        var timestamp = backup.CreatedAt.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var path = Path.Combine(backupDirectory, $"backup-{timestamp}-{backup.UsbProductId:X4}.json");

        using var file = new FileStream(path, FileMode.CreateNew, FileAccess.Write);
        JsonSerializer.Serialize(file, backup, SerializerOptions);
        return path;
    }

    /// <summary>Loads a backup written by <see cref="Save"/>.</summary>
    /// <param name="path">The backup file.</param>
    /// <returns>The backup.</returns>
    public static KeyboardBackup Load(string path)
    {
        using var file = File.OpenRead(path);
        return JsonSerializer.Deserialize<KeyboardBackup>(file, SerializerOptions)
            ?? throw new InvalidDataException($"Backup file is empty: {path}");
    }
}
