using Ak820Driver.Protocol.Screen;

namespace Ak820Driver.Device.Commands;

/// <summary>
/// Uploads pictures to the keyboard screen over the 0xFF67 collection. The keyboard keeps them, so this is
/// a stored setting: call it on request only, never per frame.
/// </summary>
public sealed class ScreenUploader(CommandClient client)
{
    /// <summary>The driver waits 2 s per report. No resend: a gap in the picture is worse than stopping.</summary>
    public static ResponsePolicy UploadPolicy { get; } = new(TimeSpan.FromSeconds(2), MaxRetries: 0);

    /// <summary>Encodes and sends the frames.</summary>
    /// <param name="frames">The frames to show.</param>
    /// <param name="byteOrder">Byte order from device info.</param>
    /// <param name="reportLength">Output report length of the collection.</param>
    /// <param name="progress">Receives the share of reports sent, 0 to 1.</param>
    /// <param name="cancellationToken">Cancels between reports.</param>
    /// <returns>How many reports were sent.</returns>
    /// <exception cref="DeviceTimeoutException">The keyboard stopped answering; the upload is incomplete.</exception>
    public async Task<int> UploadAsync(
        IReadOnlyList<ScreenFrame> frames, ScreenByteOrder byteOrder, int reportLength, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        var reports = ScreenUploadFrames.Encode(ScreenAnimationEncoder.Encode(frames, byteOrder), reportLength);
        var reportProgress = progress is null ? null : new Progress<int>(sent => progress.Report((double)sent / reports.Count));
        await client.SendReportsAsync(reports, (byte)ScreenUploadFrames.AcknowledgementOpcode, UploadPolicy, reportProgress, cancellationToken)
            .ConfigureAwait(false);
        return reports.Count;
    }
}
