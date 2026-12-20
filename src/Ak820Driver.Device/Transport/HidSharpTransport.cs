using Ak820Driver.Core.Devices;
using HidSharp;

namespace Ak820Driver.Device.Transport;

/// <summary>HidSharp-backed transport for one HID collection, using report ID 0.</summary>
internal sealed class HidSharpTransport : IHidTransport
{
    private const byte ReportId = 0;
    private const int ReportIdLength = 1;

    private readonly HidStream stream;
    private readonly int inputReportLengthWithId;

    private HidSharpTransport(HidStream stream, int outputReportLength, int inputReportLengthWithId)
    {
        this.stream = stream;
        OutputReportLength = outputReportLength;
        this.inputReportLengthWithId = inputReportLengthWithId;
    }

    public int OutputReportLength { get; }

    public static HidSharpTransport Open(HidCollectionInfo collection)
    {
        var device = DeviceList.Local
            .GetHidDevices(collection.VendorId, collection.ProductId)
            .FirstOrDefault(candidate => candidate.DevicePath == collection.DevicePath)
            ?? throw new IOException($"HID collection is no longer attached: {collection.DevicePath}");

        if (!device.TryOpen(out var stream))
        {
            throw new IOException(
                $"Could not open {collection.DevicePath}. Close other software that uses the keyboard, such as the official web driver.");
        }

        return new HidSharpTransport(
            stream,
            device.GetMaxOutputReportLength() - ReportIdLength,
            device.GetMaxInputReportLength());
    }

    public Task WriteAsync(ReadOnlyMemory<byte> reportPayload, CancellationToken cancellationToken)
    {
        if (reportPayload.Length != OutputReportLength)
        {
            throw new ArgumentException(
                $"Report payload must be {OutputReportLength} bytes, got {reportPayload.Length}.", nameof(reportPayload));
        }

        var report = new byte[ReportIdLength + reportPayload.Length];
        report[0] = ReportId;
        reportPayload.CopyTo(report.AsMemory(ReportIdLength));
        return Task.Run(() => stream.Write(report), cancellationToken);
    }

    public Task<byte[]?> ReadAsync(TimeSpan timeout, CancellationToken cancellationToken) =>
        Task.Run(() => ReadWithTimeout(timeout), cancellationToken);

    public void Dispose() => stream.Dispose();

    private byte[]? ReadWithTimeout(TimeSpan timeout)
    {
        var report = new byte[inputReportLengthWithId];
        stream.ReadTimeout = Math.Max(1, (int)Math.Ceiling(timeout.TotalMilliseconds));
        try
        {
            var bytesRead = stream.Read(report, 0, report.Length);
            return report.AsSpan(ReportIdLength, bytesRead - ReportIdLength).ToArray();
        }
        catch (TimeoutException)
        {
            return null;
        }
    }
}
