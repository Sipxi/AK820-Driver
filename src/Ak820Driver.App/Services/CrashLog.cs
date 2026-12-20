using Avalonia.Threading;

namespace Ak820Driver.App.Services;

/// <summary>Writes unhandled exceptions to <c>%APPDATA%\KeyPulse\logs\crash.log</c> before the app goes down.</summary>
public static class CrashLog
{
    public static string FilePath { get; } =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "KeyPulse", "logs", "crash.log");

    public static void Install()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, eventArgs) => Write(eventArgs.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, eventArgs) => Write(eventArgs.Exception);
        Dispatcher.UIThread.UnhandledException += (_, eventArgs) => Write(eventArgs.Exception);
    }

    private static void Write(Exception? exception)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.AppendAllText(FilePath, $"{DateTimeOffset.Now:O} KeyPulse {typeof(CrashLog).Assembly.GetName().Version}{Environment.NewLine}{exception}{Environment.NewLine}{Environment.NewLine}");
        }
        catch (IOException)
        {
            // Nothing sensible left to do while crashing.
        }
    }
}
