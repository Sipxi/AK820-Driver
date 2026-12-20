namespace Ak820Driver.Core.Settings;

/// <summary>Locations under <c>%APPDATA%\AK820ProDriver</c>, shared by the app and the command-line tools.</summary>
public static class AppDataPaths
{
    private static readonly string ApplicationData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

    /// <summary>The folder that holds everything the driver stores.</summary>
    public static string Root { get; } = Path.Combine(ApplicationData, "AK820ProDriver");

    /// <summary>The folder used by version 0.1.0, when the project was called KeyPulse.</summary>
    public static string LegacyRoot { get; } = Path.Combine(ApplicationData, "KeyPulse");

    /// <summary>The app settings file.</summary>
    public static string SettingsFile { get; } = Path.Combine(Root, LegacyDataMigration.SettingsFileName);

    /// <summary>The folder with keyboard backups.</summary>
    public static string BackupDirectory { get; } = Path.Combine(Root, LegacyDataMigration.BackupDirectoryName);

    /// <summary>The folder with diagnostic logs.</summary>
    public static string LogDirectory { get; } = Path.Combine(Root, "logs");
}
