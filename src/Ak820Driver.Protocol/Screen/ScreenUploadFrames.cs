namespace Ak820Driver.Protocol.Screen;

/// <summary>
/// Splits screen upload content into reports for the wired 0xFF67 collection, like the driver's
/// <c>setTftUserAnimation</c>: header <c>AA 50 index(LE) count(LE) 50 06</c>, then up to report length − 8
/// content bytes, zero padded. The keyboard answers each report with opcode 0x41.
/// </summary>
public static class ScreenUploadFrames
{
    /// <summary>Opcode the keyboard answers every upload report with (<c>SET_LED_USER_ANIMATION</c>).</summary>
    public const Opcode AcknowledgementOpcode = Opcode.SetLedUserAnimation;

    /// <summary>Output report length of the 0xFF67 collection without the report ID.</summary>
    public const int ReportLength = 4104;

    private const int HeaderLength = 8;
    private const byte TrailerLow = 0x50;
    private const byte TrailerHigh = 0x06;

    /// <summary>How many reports an upload of the given size takes.</summary>
    /// <param name="contentLength">Length of the upload content.</param>
    /// <param name="reportLength">The collection's output report length.</param>
    /// <returns>The report count.</returns>
    public static int CountReports(int contentLength, int reportLength = ReportLength)
    {
        var chunkCapacity = reportLength - HeaderLength;
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(chunkCapacity, 0, nameof(reportLength));
        return (contentLength + chunkCapacity - 1) / chunkCapacity;
    }

    /// <summary>Encodes the content into reports.</summary>
    /// <param name="content">Output of <see cref="ScreenAnimationEncoder.Encode"/>.</param>
    /// <param name="reportLength">The collection's output report length.</param>
    /// <returns>The reports in sending order.</returns>
    public static IReadOnlyList<byte[]> Encode(ReadOnlySpan<byte> content, int reportLength = ReportLength)
    {
        ArgumentOutOfRangeException.ThrowIfZero(content.Length, nameof(content));
        var chunkCapacity = reportLength - HeaderLength;
        var reportCount = CountReports(content.Length, reportLength);
        var reports = new List<byte[]>(reportCount);
        for (var reportIndex = 0; reportIndex < reportCount; reportIndex++)
        {
            var report = new byte[reportLength];
            report[0] = Framing.FrameLayout.RequestMagic;
            report[1] = (byte)Opcode.SetTftUserAnimation;
            report[2] = (byte)reportIndex;
            report[3] = (byte)(reportIndex >> 8);
            report[4] = (byte)reportCount;
            report[5] = (byte)(reportCount >> 8);
            report[6] = TrailerLow;
            report[7] = TrailerHigh;
            var offset = reportIndex * chunkCapacity;
            content.Slice(offset, Math.Min(chunkCapacity, content.Length - offset)).CopyTo(report.AsSpan(HeaderLength));
            reports.Add(report);
        }

        return reports;
    }
}
