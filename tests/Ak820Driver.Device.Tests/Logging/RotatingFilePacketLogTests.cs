using Ak820Driver.Device.Logging;

namespace Ak820Driver.Device.Tests.Logging;

public sealed class RotatingFilePacketLogTests : IDisposable
{
    private readonly string logDirectory = Path.Combine(Path.GetTempPath(), "ak820driver-tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public void Writes_direction_and_hex()
    {
        var log = new RotatingFilePacketLog(Path.Combine(logDirectory, "packets.log"));

        log.Record(PacketDirection.Sent, [0xAA, 0x10]);
        log.Record(PacketDirection.Received, [0x55, 0x10]);

        var lines = File.ReadAllLines(log.LogFilePath);
        Assert.EndsWith("TX AA10", lines[0], StringComparison.Ordinal);
        Assert.EndsWith("RX 5510", lines[1], StringComparison.Ordinal);
    }

    [Fact]
    public void Rotates_when_the_file_is_full_and_keeps_a_limited_number_of_files()
    {
        var log = new RotatingFilePacketLog(Path.Combine(logDirectory, "packets.log"), maxFileBytes: 10, retainedFileCount: 2);

        for (var index = 0; index < 5; index++)
        {
            log.Record(PacketDirection.Sent, [0xAA, (byte)index]);
        }

        Assert.Equal(
            ["packets.1.log", "packets.2.log", "packets.log"],
            Directory.GetFiles(logDirectory).Select(Path.GetFileName).Order(StringComparer.Ordinal));
        Assert.EndsWith("TX AA04", File.ReadAllText(log.LogFilePath).Trim(), StringComparison.Ordinal);
    }

    public void Dispose()
    {
        if (Directory.Exists(logDirectory))
        {
            Directory.Delete(logDirectory, recursive: true);
        }
    }
}
