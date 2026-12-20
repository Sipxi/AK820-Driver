namespace Ak820Driver.Protocol.Screen;

/// <summary>Size of the AK820 Pro screen (the driver's <c>tftConfig</c>: 128 × 128).</summary>
public static class ScreenGeometry
{
    /// <summary>Pixels per row.</summary>
    public const int Width = 128;

    /// <summary>Rows.</summary>
    public const int Height = 128;

    /// <summary>Pixels per frame.</summary>
    public const int PixelCount = Width * Height;
}
