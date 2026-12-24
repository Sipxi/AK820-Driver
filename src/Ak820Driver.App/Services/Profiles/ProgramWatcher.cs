using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace Ak820Driver.App.Services.Profiles;

/// <summary>Reads process names of programs with windows. Window titles are never read.</summary>
public static class ProgramWatcher
{
    /// <summary>Windows' own helpers that own windows but are not programs a user would pick.</summary>
    private static readonly HashSet<string> HiddenPrograms =
        new(["ApplicationFrameHost", "TextInputHost", OwnName], StringComparer.OrdinalIgnoreCase);

    private static string OwnName => Path.GetFileNameWithoutExtension(Environment.ProcessPath) ?? string.Empty;

    /// <summary>The program in front, or null when Windows reports none.</summary>
    public static string? ReadActiveProgram()
    {
        var window = GetForegroundWindow();
        if (window == 0 || GetWindowThreadProcessId(window, out var processId) == 0)
        {
            return null;
        }

        try
        {
            using var process = Process.GetProcessById((int)processId);
            return process.ProcessName;
        }
        catch (Exception exception) when (exception is ArgumentException or InvalidOperationException or Win32Exception)
        {
            // The program closed in the meantime, or Windows does not let us look at it.
            return null;
        }
    }

    /// <summary>Names of the running programs that have a window, sorted.</summary>
    public static IReadOnlyList<string> ReadRunningPrograms()
    {
        var names = new SortedSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                if (HasWindow(process) && !HiddenPrograms.Contains(process.ProcessName))
                {
                    names.Add(process.ProcessName);
                }
            }
        }

        return [.. names];
    }

    private static bool HasWindow(Process process)
    {
        try
        {
            return process.MainWindowHandle != 0;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(nint window, out uint processId);
}
