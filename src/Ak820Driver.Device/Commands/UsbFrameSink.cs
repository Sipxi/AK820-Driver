using Ak820Driver.Core.Lighting;
using Ak820Driver.Protocol.Commands;

namespace Ak820Driver.Device.Commands;

/// <summary>
/// Sends frames over the USB per-key stream (0x32). The keyboard answers every chunk, so each frame waits
/// for its answers like the driver does (50 ms per chunk). A frame without an answer is skipped; only when
/// the keyboard stays quiet for <see cref="MaxSilence"/> does sending fail, so the connection is dropped.
/// </summary>
public sealed class UsbFrameSink : IFrameSink
{
    /// <summary>The driver's wait per chunk. No resend: the next frame replaces a missed one.</summary>
    public static ResponsePolicy ChunkPolicy { get; } = new(TimeSpan.FromMilliseconds(50), MaxRetries: 0);

    /// <summary>How long the keyboard may stay quiet before the stream counts as lost. Covers a screen upload's flash write.</summary>
    public static readonly TimeSpan MaxSilence = TimeSpan.FromSeconds(2);

    private readonly CommandClient client;
    private readonly IReadOnlyList<int> ledIndices;
    private readonly TimeProvider timeProvider;
    private DateTimeOffset? quietSince;

    /// <summary>Creates the sink.</summary>
    /// <param name="client">Client on the wired control collection.</param>
    /// <param name="ledIndices">LED index of every lit key, in the order frames list their colors.</param>
    /// <param name="timeProvider">Clock for measuring silence.</param>
    public UsbFrameSink(CommandClient client, IReadOnlyList<int> ledIndices, TimeProvider timeProvider)
    {
        this.client = client;
        this.ledIndices = ledIndices;
        this.timeProvider = timeProvider;
    }

    /// <summary>Frames skipped because a chunk got no answer.</summary>
    public int SkippedFrames { get; private set; }

    /// <inheritdoc />
    /// <exception cref="DeviceTimeoutException">The keyboard has not answered for longer than <see cref="MaxSilence"/>.</exception>
    public void Send(IReadOnlyList<RgbColor> colorsInLedOrder)
    {
        try
        {
            client.ExecuteAsync(LiveFrameUsbCommand.Request(ledIndices, colorsInLedOrder), ChunkPolicy, CancellationToken.None).GetAwaiter().GetResult();
            quietSince = null;
        }
        catch (DeviceTimeoutException)
        {
            SkippedFrames++;
            var now = timeProvider.GetUtcNow();
            quietSince ??= now;
            if (now - quietSince.Value > MaxSilence)
            {
                throw new DeviceTimeoutException($"The keyboard has not answered live frames for {(now - quietSince.Value).TotalSeconds:F1} s.");
            }
        }
    }
}
