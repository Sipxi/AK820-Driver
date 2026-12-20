using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;

namespace Ak820Driver.Effects.Rendering;

/// <summary>
/// Frame clock on a Windows high-resolution waitable timer, so 30 or 60 FPS land on time instead of
/// on the default ~15.6 ms timer grid. Keeps a fixed schedule; when a frame runs late it skips ahead
/// instead of bursting to catch up. Falls back to a plain sleep where the timer is unavailable.
/// </summary>
public sealed class HighResolutionFrameClock : IFrameClock, IDisposable
{
    private const uint CreateWaitableTimerHighResolution = 0x2;
    private const uint TimerAllAccess = 0x1F0003;

    private readonly Stopwatch stopwatch = Stopwatch.StartNew();
    private readonly WaitHandle? timerHandle;
    private TimeSpan nextDeadline;

    /// <param name="framesPerSecond">Target frame rate.</param>
    public HighResolutionFrameClock(int framesPerSecond)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(framesPerSecond, 1);
        Interval = TimeSpan.FromSeconds(1.0 / framesPerSecond);
        nextDeadline = Interval;
        timerHandle = TryCreateTimer();
    }

    /// <inheritdoc />
    public TimeSpan Interval { get; }

    /// <inheritdoc />
    public bool WaitForNextFrame(CancellationToken cancellationToken)
    {
        var wait = nextDeadline - stopwatch.Elapsed;
        if (wait <= TimeSpan.Zero)
        {
            nextDeadline = stopwatch.Elapsed + Interval;
            return !cancellationToken.IsCancellationRequested;
        }

        nextDeadline += Interval;
        return timerHandle is null ? SleepFor(wait, cancellationToken) : WaitOnTimer(wait, cancellationToken);
    }

    /// <inheritdoc />
    public void Dispose() => timerHandle?.Dispose();

    private bool WaitOnTimer(TimeSpan wait, CancellationToken cancellationToken)
    {
        var relativeDueTime = -wait.Ticks;
        if (!SetWaitableTimer(timerHandle!.SafeWaitHandle, ref relativeDueTime, 0, IntPtr.Zero, IntPtr.Zero, false))
        {
            return SleepFor(wait, cancellationToken);
        }

        return WaitHandle.WaitAny([timerHandle, cancellationToken.WaitHandle]) == 0;
    }

    private static bool SleepFor(TimeSpan wait, CancellationToken cancellationToken) =>
        !cancellationToken.WaitHandle.WaitOne(wait);

    private static WaitHandle? TryCreateTimer()
    {
        if (!OperatingSystem.IsWindows())
        {
            return null;
        }

        var handle = CreateWaitableTimerExW(IntPtr.Zero, null, CreateWaitableTimerHighResolution, TimerAllAccess);
        if (handle.IsInvalid)
        {
            handle.Dispose();
            return null;
        }

        return new TimerWaitHandle(handle);
    }

    [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    private static extern SafeWaitHandle CreateWaitableTimerExW(IntPtr timerAttributes, string? timerName, uint flags, uint desiredAccess);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWaitableTimer(
        SafeWaitHandle timer, ref long dueTime, int period, IntPtr completionRoutine, IntPtr completionArgument, [MarshalAs(UnmanagedType.Bool)] bool resume);

    private sealed class TimerWaitHandle : WaitHandle
    {
        public TimerWaitHandle(SafeWaitHandle handle) => SafeWaitHandle = handle;
    }
}
