namespace Ak820Driver.Protocol.Screen;

/// <summary>Pixel byte order on the screen, from device info byte 35 (<c>tftColorByteOrder</c>).</summary>
public enum ScreenByteOrder
{
    /// <summary>Value 0: low byte first. The AK820 Pro on firmware 1.20 reports this.</summary>
    LowByteFirst = 0,

    /// <summary>Value 1: high byte first.</summary>
    HighByteFirst = 1,
}
