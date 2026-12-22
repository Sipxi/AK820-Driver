using Ak820Driver.Core.Devices;
using Ak820Driver.Device.Commands;
using Ak820Driver.Device.Discovery;
using Ak820Driver.Device.Transport;
using Ak820Driver.Protocol.Safety;
using Ak820Driver.Protocol.Screen;

namespace Ak820Driver.Device.Screen;

/// <summary>
/// The keyboard screen over the cable: finds it, reads what it can show and uploads pictures.
/// An upload replaces the stored picture, which cannot be read back first. One operation runs at a time.
/// </summary>
public sealed class WiredScreen(ControlCollectionLocator controlLocator, ScreenCollectionLocator screenLocator, IHidTransportOpener opener)
{
    private readonly SemaphoreSlim oneAtATime = new(1, 1);

    /// <summary>Checks whether the keyboard is plugged in by cable. Enumerates only.</summary>
    /// <returns>True when both the control and the screen collection are there.</returns>
    public bool IsAttached() => FindCollections() is not null;

    /// <summary>Reads the screen info over the cable.</summary>
    /// <param name="cancellationToken">Cancels the query.</param>
    /// <returns>The screen info.</returns>
    /// <exception cref="CableNotConnectedException">No cable.</exception>
    /// <exception cref="InvalidDataException">The keyboard reports no usable screen.</exception>
    /// <exception cref="DeviceTimeoutException">The keyboard did not answer.</exception>
    public async Task<WiredScreenInfo> ReadInfoAsync(CancellationToken cancellationToken)
    {
        await oneAtATime.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            return await ReadInfoAsync(RequireCollections().Control, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            oneAtATime.Release();
        }
    }

    /// <summary>Checks the frames against the screen info and uploads them over the screen collection only.</summary>
    /// <param name="frames">The frames, at most <see cref="WiredScreenInfo.MaxFrames"/>.</param>
    /// <param name="info">Screen info read over the cable, by <see cref="ReadInfoAsync(CancellationToken)"/> or from an open cable connection.</param>
    /// <param name="progress">Receives the share of reports sent, 0 to 1.</param>
    /// <param name="cancellationToken">Cancels between reports; the screen is then left incomplete.</param>
    /// <returns>How many reports were sent.</returns>
    /// <exception cref="CableNotConnectedException">No cable.</exception>
    /// <exception cref="ArgumentException">More frames than the keyboard takes.</exception>
    /// <exception cref="DeviceTimeoutException">The keyboard stopped answering; the upload is incomplete.</exception>
    public async Task<int> UploadAsync(IReadOnlyList<ScreenFrame> frames, WiredScreenInfo info, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(frames);
        ArgumentNullException.ThrowIfNull(info);
        if (frames.Count > info.MaxFrames)
        {
            throw new ArgumentException($"The keyboard takes at most {info.MaxFrames} frames, got {frames.Count}.", nameof(frames));
        }

        await oneAtATime.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            using var screenTransport = opener.Open(RequireCollections().Screen, OpcodeAllowlists.ScreenUpload);
            var uploader = new ScreenUploader(new CommandClient(screenTransport));
            return await uploader.UploadAsync(frames, info.ByteOrder, screenTransport.OutputReportLength, progress, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            oneAtATime.Release();
        }
    }

    private async Task<WiredScreenInfo> ReadInfoAsync(HidCollectionInfo controlCollection, CancellationToken cancellationToken)
    {
        using var controlTransport = opener.Open(controlCollection, OpcodeAllowlists.DeviceInfoOnly);
        var reading = await new KeyboardQueries(new CommandClient(controlTransport)).GetDeviceInfoAsync(ResponsePolicy.Default, cancellationToken).ConfigureAwait(false);
        return WiredScreenInfo.FromDeviceInfo(reading.Info);
    }

    private (HidCollectionInfo Control, HidCollectionInfo Screen) RequireCollections() =>
        FindCollections() ?? throw new CableNotConnectedException();

    private (HidCollectionInfo Control, HidCollectionInfo Screen)? FindCollections()
    {
        var control = controlLocator.Find(ConnectionTarget.Wired)?.ControlCollection;
        var screen = screenLocator.FindWired();
        return control is not null && screen is not null ? (control, screen) : null;
    }
}
