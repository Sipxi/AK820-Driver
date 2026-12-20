using System.Runtime.InteropServices;
using Ak820Driver.Effects.Live;

namespace Ak820Driver.App.Services.Live;

/// <summary>Measures CPU, memory and GPU load. Loads are averages since the previous reading.</summary>
public sealed class SystemLoadReader : ISampleSource<SystemLoad>
{
    private readonly GraphicsLoadCounter graphics = new();
    private (ulong Idle, ulong Total) previousTimes = ReadProcessorTimes();

    public SystemLoad Read() => new(ReadProcessorLoad(), ReadMemoryLoad(), graphics.Read());

    public void Dispose() => graphics.Dispose();

    private double ReadProcessorLoad()
    {
        var times = ReadProcessorTimes();
        var total = times.Total - previousTimes.Total;
        var idle = times.Idle - previousTimes.Idle;
        previousTimes = times;
        return total == 0 ? 0 : Math.Clamp(1 - idle / (double)total, 0, 1);
    }

    // Windows counts idle time as part of kernel time.
    private static (ulong Idle, ulong Total) ReadProcessorTimes() =>
        GetSystemTimes(out var idle, out var kernel, out var user) ? (idle, kernel + user) : (0, 0);

    private static double ReadMemoryLoad()
    {
        var status = new MemoryStatus { Length = (uint)Marshal.SizeOf<MemoryStatus>() };
        return GlobalMemoryStatusEx(ref status) ? status.LoadPercent / 100.0 : 0;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatus
    {
        public uint Length;
        public uint LoadPercent;
        public ulong TotalPhysical;
        public ulong AvailablePhysical;
        public ulong TotalPageFile;
        public ulong AvailablePageFile;
        public ulong TotalVirtual;
        public ulong AvailableVirtual;
        public ulong AvailableExtendedVirtual;
    }

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatus status);
}
