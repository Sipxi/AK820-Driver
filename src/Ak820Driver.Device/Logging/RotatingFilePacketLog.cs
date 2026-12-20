using System.Globalization;

namespace Ak820Driver.Device.Logging;

/// <summary>
/// Writes traffic as timestamped hex lines to a file and rotates it by size:
/// <c>packets.log</c> becomes <c>packets.1.log</c> and so on, keeping a fixed number of old files.
/// </summary>
public sealed class RotatingFilePacketLog : IPacketLog
{
    private readonly string logFilePath;
    private readonly long maxFileBytes;
    private readonly int retainedFileCount;
    private readonly Lock writeLock = new();

    /// <summary>Creates the log; the directory is created if missing.</summary>
    /// <param name="logFilePath">Path of the active log file.</param>
    /// <param name="maxFileBytes">Size at which the file is rotated.</param>
    /// <param name="retainedFileCount">Number of rotated files to keep.</param>
    public RotatingFilePacketLog(string logFilePath, long maxFileBytes = 1_000_000, int retainedFileCount = 3)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(logFilePath);
        this.logFilePath = Path.GetFullPath(logFilePath);
        this.maxFileBytes = maxFileBytes;
        this.retainedFileCount = retainedFileCount;
        Directory.CreateDirectory(Path.GetDirectoryName(this.logFilePath)!);
    }

    /// <summary>Path of the active log file.</summary>
    public string LogFilePath => logFilePath;

    /// <inheritdoc />
    public void Record(PacketDirection direction, ReadOnlySpan<byte> reportPayload)
    {
        var line = FormatLine(direction, reportPayload);
        lock (writeLock)
        {
            RotateIfFull();
            File.AppendAllText(logFilePath, line);
        }
    }

    private static string FormatLine(PacketDirection direction, ReadOnlySpan<byte> reportPayload)
    {
        var timestamp = DateTimeOffset.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
        var marker = direction == PacketDirection.Sent ? "TX" : "RX";
        return $"{timestamp} {marker} {Convert.ToHexString(reportPayload)}{Environment.NewLine}";
    }

    private void RotateIfFull()
    {
        if (!File.Exists(logFilePath) || new FileInfo(logFilePath).Length < maxFileBytes)
        {
            return;
        }

        File.Delete(RotatedPath(retainedFileCount));
        for (var index = retainedFileCount - 1; index >= 1; index--)
        {
            if (File.Exists(RotatedPath(index)))
            {
                File.Move(RotatedPath(index), RotatedPath(index + 1));
            }
        }

        File.Move(logFilePath, RotatedPath(1));
    }

    private string RotatedPath(int index) =>
        Path.ChangeExtension(logFilePath, $"{index}{Path.GetExtension(logFilePath)}");
}
