using Microsoft.Win32;

namespace Ak820Driver.App.Services;

/// <summary>Adds or removes AK820 Pro Driver from the current user's sign-in startup list (HKCU Run key).</summary>
public static class AutostartRegistration
{
    public const string MinimizedArgument = "--minimized";

    private const string RunKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "AK820ProDriver";
    private const string LegacyValueName = "KeyPulse";

    public static bool IsEnabled()
    {
        using var runKey = Registry.CurrentUser.OpenSubKey(RunKeyPath);
        return runKey?.GetValue(ValueName) is string || runKey?.GetValue(LegacyValueName) is string;
    }

    public static void Set(bool enabled)
    {
        using var runKey = Registry.CurrentUser.CreateSubKey(RunKeyPath);
        if (enabled)
        {
            runKey.SetValue(ValueName, $"\"{Environment.ProcessPath}\" {MinimizedArgument}");
        }
        else
        {
            runKey.DeleteValue(ValueName, throwOnMissingValue: false);
        }

        runKey.DeleteValue(LegacyValueName, throwOnMissingValue: false);
    }
}
