namespace KeyPulse.Cli;

/// <summary>Data files shipped next to the executable.</summary>
internal static class BundledFiles
{
    public static string AnsiLayoutFile { get; } = Path.Combine(AppContext.BaseDirectory, "layouts", "ak820pro-ansi.json");
}
