using Ak820Driver.Core.Lighting;

namespace Ak820Driver.Effects.Live;

/// <summary>Every key takes the color of the part of the screen above it and follows changes smoothly.</summary>
/// <param name="latestColors">Returns the newest screen colors, or null before the first capture.</param>
public sealed class ScreenAmbientEffect(Func<ScreenColors?> latestColors) : IFrameEffect
{
    private const double SmoothingSeconds = 0.18;

    private double[] smoothedChannels = [];

    /// <inheritdoc />
    public string Name => "ambient";

    /// <inheritdoc />
    public RgbColor[] Render(EffectFrameContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var keys = context.Layout.Keys;
        Array.Resize(ref smoothedChannels, keys.Count * 3);
        var (width, height) = (context.Layout.Width, context.Layout.Height);
        var colors = latestColors();
        var approach = 1 - Math.Exp(-context.Elapsed.TotalSeconds / SmoothingSeconds);

        var frame = new RgbColor[keys.Count];
        for (var position = 0; position < keys.Count; position++)
        {
            var target = colors?.At(keys[position].CenterX / width, keys[position].CenterY / height) ?? RgbColor.Black;
            frame[position] = new RgbColor(
                Approach(position * 3, target.Red, approach),
                Approach(position * 3 + 1, target.Green, approach),
                Approach(position * 3 + 2, target.Blue, approach));
        }

        return frame;
    }

    private byte Approach(int channel, byte target, double share)
    {
        smoothedChannels[channel] += (target - smoothedChannels[channel]) * share;
        return (byte)Math.Round(smoothedChannels[channel]);
    }
}
