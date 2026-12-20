using System.Collections.Concurrent;
using System.Runtime.InteropServices;

namespace Ak820Driver.App.Services.Hotkeys;

/// <summary>
/// Registers hotkeys with Windows and reports presses. Windows only tells the app about its own
/// combinations; no keyboard hook is used and no other input is seen. Windows ties hotkeys to the
/// thread that registers them, so a dedicated thread does it and works without any window.
/// </summary>
public sealed class GlobalHotkeyListener : IDisposable
{
    private const uint HotkeyMessage = 0x0312;
    private const uint RunQueuedWorkMessage = 0x8001;
    private const uint QuitMessage = 0x0012;
    private const uint NoRepeatFlag = 0x4000;
    private const uint NoRemoval = 0;

    private readonly ConcurrentQueue<Action> queuedWork = new();
    private readonly ManualResetEventSlim messageQueueReady = new();
    private readonly Thread thread;
    private readonly List<int> registeredIds = [];
    private uint threadId;

    public GlobalHotkeyListener()
    {
        thread = new Thread(RunMessageLoop) { IsBackground = true, Name = "Global hotkeys" };
        thread.Start();
        messageQueueReady.Wait();
    }

    /// <summary>Raised on the listener thread with the id of the pressed hotkey.</summary>
    public event Action<int>? Pressed;

    /// <summary>Replaces all registered hotkeys.</summary>
    /// <param name="registrations">The wanted hotkeys.</param>
    /// <returns>Ids Windows refused, usually because another program has the combination.</returns>
    public Task<IReadOnlySet<int>> ReplaceAsync(IReadOnlyList<HotkeyRegistration> registrations)
    {
        var completion = new TaskCompletionSource<IReadOnlySet<int>>(TaskCreationOptions.RunContinuationsAsynchronously);
        queuedWork.Enqueue(() => completion.SetResult(Replace(registrations)));
        if (!PostThreadMessage(threadId, RunQueuedWorkMessage, 0, 0))
        {
            completion.TrySetException(new InvalidOperationException("The hotkey thread is not running."));
        }

        return completion.Task;
    }

    public void Dispose()
    {
        // Windows drops the thread's hotkeys when it ends.
        PostThreadMessage(threadId, QuitMessage, 0, 0);
        thread.Join(TimeSpan.FromSeconds(1));
        messageQueueReady.Dispose();
    }

    private void RunMessageLoop()
    {
        threadId = GetCurrentThreadId();

        // Messages can be posted to a thread only after its first message call creates the queue.
        PeekMessage(out _, 0, 0, 0, NoRemoval);
        messageQueueReady.Set();

        while (GetMessage(out var message, 0, 0, 0) > 0)
        {
            switch (message.Id)
            {
                case HotkeyMessage:
                    Pressed?.Invoke((int)message.WordParameter);
                    break;
                case RunQueuedWorkMessage:
                    while (queuedWork.TryDequeue(out var work))
                    {
                        work();
                    }

                    break;
            }
        }
    }

    private HashSet<int> Replace(IReadOnlyList<HotkeyRegistration> registrations)
    {
        registeredIds.ForEach(id => UnregisterHotKey(0, id));
        registeredIds.Clear();

        var refusedIds = new HashSet<int>();
        foreach (var registration in registrations)
        {
            var flags = (uint)registration.Gesture.Modifiers | (registration.RepeatsWhileHeld ? 0 : NoRepeatFlag);
            if (RegisterHotKey(0, registration.Id, flags, (uint)registration.Gesture.VirtualKey))
            {
                registeredIds.Add(registration.Id);
            }
            else
            {
                refusedIds.Add(registration.Id);
            }
        }

        return refusedIds;
    }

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

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool RegisterHotKey(nint window, int id, uint modifiers, uint virtualKey);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool UnregisterHotKey(nint window, int id);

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
}
