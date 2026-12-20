namespace Ak820Driver.Core.Settings;

/// <summary>Copies settings and keyboard backups from the folder used under the project's old name.</summary>
public static class LegacyDataMigration
{
    internal const string SettingsFileName = "settings.json";
    internal const string BackupDirectoryName = "backups";

    /// <summary>
    /// Copies the data unless the new folder already has settings. Existing files are never
    /// overwritten and the old folder is left as it was.
    /// </summary>
    /// <param name="legacyRoot">The old data folder.</param>
    /// <param name="root">The current data folder.</param>
    /// <returns><see langword="true"/> when the old settings were copied.</returns>
    public static bool CopyIfNeeded(string legacyRoot, string root)
    {
        var legacySettings = Path.Combine(legacyRoot, SettingsFileName);
        var settings = Path.Combine(root, SettingsFileName);
        if (File.Exists(settings) || !Directory.Exists(legacyRoot))
        {
            return false;
        }

        CopyMissingBackups(Path.Combine(legacyRoot, BackupDirectoryName), Path.Combine(root, BackupDirectoryName));
        if (!File.Exists(legacySettings))
        {
            return false;
        }

        // Settings go last: their presence marks the migration as complete, so a failed one is retried.
        Directory.CreateDirectory(root);
        var temporaryPath = settings + ".tmp";
        File.Copy(legacySettings, temporaryPath, overwrite: true);
        File.Move(temporaryPath, settings);
        return true;
    }

    private static void CopyMissingBackups(string legacyDirectory, string directory)
    {
        if (!Directory.Exists(legacyDirectory))
        {
            return;
        }

        Directory.CreateDirectory(directory);
        foreach (var legacyBackup in Directory.EnumerateFiles(legacyDirectory))
        {
            var backup = Path.Combine(directory, Path.GetFileName(legacyBackup));
            if (!File.Exists(backup))
            {
                File.Copy(legacyBackup, backup);
            }
        }
    }
}
