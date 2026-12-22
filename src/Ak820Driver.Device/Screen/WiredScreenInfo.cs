using Ak820Driver.Protocol.Commands;
using Ak820Driver.Protocol.Screen;

namespace Ak820Driver.Device.Screen;

/// <summary>What the keyboard tells about its screen over the cable.</summary>
/// <param name="FirmwareVersion">Firmware version, for display.</param>
/// <param name="MaxFrames">How many frames one upload may have.</param>
/// <param name="ByteOrder">Pixel byte order.</param>
public sealed record WiredScreenInfo(string FirmwareVersion, int MaxFrames, ScreenByteOrder ByteOrder)
{
    private const byte NoScreen = 0xFF;

    /// <summary>The most frames the upload header has room for.</summary>
    public const int HeaderFrameLimit = ScreenAnimationEncoder.HeaderLength - 2;

    /// <summary>Reads the screen fields of the device info.</summary>
    /// <param name="info">Device info read over the cable.</param>
    /// <returns>The screen info.</returns>
    /// <exception cref="InvalidDataException">The keyboard reports no screen or values the app does not know.</exception>
    public static WiredScreenInfo FromDeviceInfo(DeviceInfo info)
    {
        ArgumentNullException.ThrowIfNull(info);
        if (info.TftDirection == NoScreen || info.TftMaxFrames == 0)
        {
            throw new InvalidDataException("The keyboard reports no screen.");
        }

        if (info.TftColorByteOrder > (byte)ScreenByteOrder.HighByteFirst)
        {
            throw new InvalidDataException($"The keyboard reports an unknown screen byte order ({info.TftColorByteOrder}).");
        }

        return new WiredScreenInfo(info.FirmwareVersion, Math.Min((int)info.TftMaxFrames, HeaderFrameLimit), (ScreenByteOrder)info.TftColorByteOrder);
    }
}
