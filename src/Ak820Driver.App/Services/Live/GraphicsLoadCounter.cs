using System.Runtime.InteropServices;

namespace Ak820Driver.App.Services.Live;

/// <summary>
/// Reads GPU load from the Windows "GPU Engine" performance counters: the 3D engine use of all
/// programs added up.
/// </summary>
public sealed class GraphicsLoadCounter : IDisposable
{
    private const string CounterPath = @"\GPU Engine(*engtype_3D)\Utilization Percentage";
    private const uint FormatAsDouble = 0x00000200;
    private const uint MoreDataStatus = 0x800007D2;

    private readonly nint query;
    private readonly nint counter;
    private readonly bool isAvailable;

    public GraphicsLoadCounter()
    {
        isAvailable = PdhOpenQuery(null, 0, out query) == 0
            && PdhAddEnglishCounter(query, CounterPath, 0, out counter) == 0;
        if (isAvailable)
        {
            _ = PdhCollectQueryData(query);
        }
    }

    /// <summary>Load since the previous reading, 0..1, or null when Windows does not report it.</summary>
    public double? Read()
    {
        if (!isAvailable || PdhCollectQueryData(query) != 0)
        {
            return null;
        }

        uint size = 0;
        if (PdhGetFormattedCounterArray(counter, FormatAsDouble, ref size, out _, 0) != MoreDataStatus)
        {
            return null;
        }

        var buffer = Marshal.AllocHGlobal((int)size);
        try
        {
            return PdhGetFormattedCounterArray(counter, FormatAsDouble, ref size, out var count, buffer) == 0
                ? Math.Clamp(SumOf(buffer, (int)count) / 100, 0, 1)
                : null;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    public void Dispose()
    {
        if (query != 0)
        {
            _ = PdhCloseQuery(query);
        }
    }

    private static double SumOf(nint items, int count)
    {
        var sum = 0.0;
        for (var index = 0; index < count; index++)
        {
            var item = Marshal.PtrToStructure<CounterItem>(items + index * Marshal.SizeOf<CounterItem>());
            sum += item.Status is 0 or 1 ? item.Value : 0;
        }

        return sum;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct CounterItem
    {
        public nint Name;
        public uint Status;
        public double Value;
    }

    [DllImport("pdh.dll", EntryPoint = "PdhOpenQueryW", CharSet = CharSet.Unicode)]
    private static extern uint PdhOpenQuery(string? dataSource, nint userData, out nint query);

    [DllImport("pdh.dll", EntryPoint = "PdhAddEnglishCounterW", CharSet = CharSet.Unicode)]
    private static extern uint PdhAddEnglishCounter(nint query, string path, nint userData, out nint counter);

    [DllImport("pdh.dll")]
    private static extern uint PdhCollectQueryData(nint query);

    [DllImport("pdh.dll", EntryPoint = "PdhGetFormattedCounterArrayW")]
    private static extern uint PdhGetFormattedCounterArray(nint counter, uint format, ref uint bufferSize, out uint itemCount, nint items);

    [DllImport("pdh.dll")]
    private static extern uint PdhCloseQuery(nint query);
}
