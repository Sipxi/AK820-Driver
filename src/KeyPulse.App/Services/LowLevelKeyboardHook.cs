using System.ComponentModel;
using System.Runtime.InteropServices;

namespace KeyPulse.App.Services;

/// <summary>
/// System-wide key-down notifications through a Windows low-level keyboard hook. Only the virtual-key
/// code is passed on, held keys are reported once, and nothing is stored. Install it on the UI thread
/// (the hook needs that thread's message loop); events are raised on the same thread.
/// </summary>
public sealed class LowLevelKeyboardHook : IDisposable
{
    private const int KeyboardLowLevelHook = 13;
    private const int KeyDownMessage = 0x0100;
    private const int KeyUpMessage = 0x0101;
    private const int SystemKeyDownMessage = 0x0104;
    private const int SystemKeyUpMessage = 0x0105;

    private readonly HookProcedure callback;
    private readonly HashSet<int> heldKeys = [];
    private IntPtr hookHandle;

    public LowLevelKeyboardHook()
    {
        callback = OnKeyboardEvent;
        hookHandle = SetWindowsHookEx(KeyboardLowLevelHook, callback, GetModuleHandle(null), 0);
        if (hookHandle == IntPtr.Zero)
        {
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Could not install the keyboard hook.");
        }
    }

    /// <summary>A key went down (auto-repeat while held is not reported).</summary>
    public event Action<int>? KeyPressed;

    public void Dispose()
    {
        if (hookHandle != IntPtr.Zero)
        {
            UnhookWindowsHookEx(hookHandle);
            hookHandle = IntPtr.Zero;
        }
    }

    private IntPtr OnKeyboardEvent(int code, IntPtr message, IntPtr data)
    {
        if (code >= 0)
        {
            var virtualKey = Marshal.ReadInt32(data);
            switch ((int)message)
            {
                case KeyDownMessage or SystemKeyDownMessage when heldKeys.Add(virtualKey):
                    KeyPressed?.Invoke(virtualKey);
                    break;
                case KeyUpMessage or SystemKeyUpMessage:
                    heldKeys.Remove(virtualKey);
                    break;
            }
        }

        return CallNextHookEx(hookHandle, code, message, data);
    }

    private delegate IntPtr HookProcedure(int code, IntPtr message, IntPtr data);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetWindowsHookEx(int hookType, HookProcedure procedure, IntPtr module, uint threadId);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int code, IntPtr message, IntPtr data);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr GetModuleHandle(string? moduleName);
}
