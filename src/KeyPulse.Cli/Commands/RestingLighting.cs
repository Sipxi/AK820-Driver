using KeyPulse.Core.Lighting;
using KeyPulse.Protocol.Commands;

namespace KeyPulse.Cli.Commands;

/// <summary>Works out what the keyboard shows by itself, so music can fade back to it.</summary>
internal static class RestingLighting
{
    private const byte LightingOffMode = 0x00;
    private const byte StaticMode = 0x01;
    private const double MaxDeviceBrightness = 6;

    /// <summary>
    /// The resting frame for a stored effect: its color for static mode (scaled by its brightness),
    /// black for lighting off and for animated modes, which cannot be reproduced.
    /// </summary>
    public static RgbColor[] FrameFor(LedEffect effect, int ledCount)
    {
        var color = effect.Mode switch
        {
            StaticMode => new RgbColor(effect.Red, effect.Green, effect.Blue).Scale(effect.Brightness / MaxDeviceBrightness),
            LightingOffMode => RgbColor.Black,
            _ => RgbColor.Black,
        };
        return Enumerable.Repeat(color, ledCount).ToArray();
    }
}
