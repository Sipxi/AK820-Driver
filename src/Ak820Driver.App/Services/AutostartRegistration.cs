using Microsoft.Win32;

namespace Ak820Driver.App.Services;

/// <summary>Adds or removes KeyPulse from the current user's sign-in startup list (HKCU Run key).</summary>
public static class AutostartRegistration
{
    public const string MinimizedArgument = "--minimized";

    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "KeyPulse";

    public static bool IsEnabled()
    {
        using var runKey = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        return runKey?.GetValue(ValueName) is string;
    }

    public static void Set(bool enabled)
    {
        using var runKey = Registry.CurrentUser.CreateSubKey(RunKeyPath);
        if (enabled)
        {
            runKey.SetValue(ValueName, $"\"{Environment.ProcessPath}\" {MinimizedArgument}");
        }
        else if (runKey.GetValue(ValueName) is not null)
        {
            runKey.DeleteValue(ValueName);
        }
    }
}
