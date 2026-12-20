namespace Ak820Driver.Cli;

/// <summary>Locations under %APPDATA%\KeyPulse.</summary>
internal static class AppDataPaths
{
    public static string Root { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KeyPulse");

    public static string PacketLogFile { get; } = Path.Combine(Root, "logs", "packets.log");

    public static string BackupDirectory { get; } = Path.Combine(Root, "backups");
}
