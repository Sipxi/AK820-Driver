using System.ComponentModel;
using System.Runtime.InteropServices;

namespace Ak820Driver.App.Services.Live;

/// <summary>
/// Reports key presses through a Windows low-level keyboard hook while it exists. Only the virtual-key
/// code is passed on, held keys are reported once, and nothing is stored. The hook has its own thread,
/// because Windows makes every key press wait for it: a busy UI thread would delay typing everywhere.
/// </summary>
public sealed class KeyPressWatcher : IDisposable
{
    private const int KeyboardLowLevelHook = 13;
    private const int KeyDownMessage = 0x0100;
    private const int KeyUpMessage = 0x0101;
    private const int SystemKeyDownMessage = 0x0104;
    private const int SystemKeyUpMessage = 0x0105;
    private const uint QuitMessage = 0x0012;

    private readonly Action<int> onPressed;
    private readonly HookProcedure callback;
    private readonly HashSet<int> heldKeys = [];
    private readonly Thread thread;
    private readonly TaskCompletionSource<uint> started = new();
    private readonly uint threadId;

    /// <param name="onPressed">Called on the hook thread with the virtual-key code; it must return quickly.</param>
    /// <exception cref="Win32Exception">Windows refused the hook.</exception>
    public KeyPressWatcher(Action<int> onPressed)
    {
        this.onPressed = onPressed;
        callback = OnKeyboardEvent;
        thread = new Thread(RunMessageLoop) { IsBackground = true, Name = "Key press watcher", Priority = ThreadPriority.AboveNormal };
        thread.Start();
        threadId = started.Task.GetAwaiter().GetResult();
    }

    public void Dispose()
    {
        PostThreadMessage(threadId, QuitMessage, 0, 0);
        thread.Join(TimeSpan.FromSeconds(1));
    }

    private void RunMessageLoop()
    {
        // The first message call creates the queue that the quit message is posted to.
        PeekMessage(out _, 0, 0, 0, 0);
        var hook = SetWindowsHookEx(KeyboardLowLevelHook, callback, GetModuleHandle(null), 0);
        if (hook == 0)
        {
            started.SetException(new Win32Exception(Marshal.GetLastWin32Error(), "Windows refused the keyboard hook."));
            return;
        }

        started.SetResult(GetCurrentThreadId());
        while (GetMessage(out _, 0, 0, 0) > 0)
        {
        }

        UnhookWindowsHookEx(hook);
    }

    private nint OnKeyboardEvent(int code, nint message, nint data)
    {
        if (code >= 0)
        {
            var virtualKey = Marshal.ReadInt32(data);
            switch ((int)message)
            {
                case KeyDownMessage or SystemKeyDownMessage when heldKeys.Add(virtualKey):
                    onPressed(virtualKey);
                    break;
                case KeyUpMessage or SystemKeyUpMessage:
                    heldKeys.Remove(virtualKey);
                    break;
            }
        }

        return CallNextHookEx(0, code, message, data);
    }

    private delegate nint HookProcedure(int code, nint message, nint data);

    [StructLayout(LayoutKind.Sequential)]
    private struct ThreadMessage
    {
        public nint Window;
        public uint Id;
        public nuint WordParameter;
        public nint LongParameter;
        public uint Time;
        public int CursorX;
        public int CursorY;
    }

    [DllImport("user32.dll", EntryPoint = "SetWindowsHookExW", SetLastError = true)]
    private static extern nint SetWindowsHookEx(int hookType, HookProcedure procedure, nint module, uint threadId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnhookWindowsHookEx(nint hook);

    [DllImport("user32.dll")]
    private static extern nint CallNextHookEx(nint hook, int code, nint message, nint data);

    [DllImport("user32.dll", EntryPoint = "GetMessageW")]
    private static extern int GetMessage(out ThreadMessage message, nint window, uint firstMessage, uint lastMessage);

    [DllImport("user32.dll", EntryPoint = "PeekMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PeekMessage(out ThreadMessage message, nint window, uint firstMessage, uint lastMessage, uint removal);

    [DllImport("user32.dll", EntryPoint = "PostThreadMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool PostThreadMessage(uint threadId, uint message, nuint wordParameter, nint longParameter);

    [DllImport("kernel32.dll")]
    private static extern uint GetCurrentThreadId();

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern nint GetModuleHandle(string? moduleName);
}
