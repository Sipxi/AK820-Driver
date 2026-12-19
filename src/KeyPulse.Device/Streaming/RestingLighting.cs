using KeyPulse.Core.Lighting;
using KeyPulse.Protocol.Commands;

namespace KeyPulse.Device.Streaming;

/// <summary>Works out what the keyboard shows by itself, so music can fade back to it.</summary>
public static class RestingLighting
{
    private const byte LightingOffMode = 0x00;
    private const byte StaticMode = 0x01;
    private const double MaxDeviceBrightness = 6;

    /// <summary>
    /// The resting frame for a stored effect: its color for static mode (scaled by its brightness),
    /// black for lighting off and for animated modes, which cannot be reproduced.
    /// </summary>
    /// <param name="effect">The stored effect.</param>
    /// <param name="ledCount">Number of LEDs in the frame.</param>
    /// <returns>One color per LED.</returns>
    public static RgbColor[] FrameFor(LedEffect effect, int ledCount)
    {
        ArgumentNullException.ThrowIfNull(effect);
        var color = effect.Mode switch
        {
            StaticMode => new RgbColor(effect.Red, effect.Green, effect.Blue).Scale(effect.Brightness / MaxDeviceBrightness),
            LightingOffMode => RgbColor.Black,
            _ => RgbColor.Black,
        };
        return Enumerable.Repeat(color, ledCount).ToArray();
    }
}
