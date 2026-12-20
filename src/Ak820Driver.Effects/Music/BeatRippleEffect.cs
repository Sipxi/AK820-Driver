using Ak820Driver.Core.Lighting;

namespace Ak820Driver.Effects.Music;

/// <summary>
/// On every beat a ring of light expands from the spacebar across the board and fades out.
/// Each new ring shifts the hue, and the bass keeps a faint glow underneath in the latest ring's color.
/// </summary>
public sealed class BeatRippleEffect : IFrameEffect, IDrawsOwnBackground
{
    private const string OriginKeyName = "Spacebar";
    private const double ColumnsPerSecond = 14;
    private const double RingWidth = 1.3;
    private const double HueStepPerBeat = 40;
    private const double BassGlow = 0.15;
    private static readonly TimeSpan RippleLifetime = TimeSpan.FromMilliseconds(1200);

    private readonly List<Ripple> ripples = [];
    private double latestHue = 200;

    /// <inheritdoc />
    public string Name => "ripple";

    /// <inheritdoc />
    public RgbColor[] Render(EffectFrameContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var keys = context.Layout.Keys;
        var origin = keys[Math.Max(0, context.Layout.IndexOf(OriginKeyName))];
        if (context.Audio.IsBeat)
        {
            latestHue += HueStepPerBeat;
            ripples.Add(new Ripple(context.Time, latestHue));
        }

        ripples.RemoveAll(ripple => context.Time - ripple.StartedAt > RippleLifetime);
        return keys.Select(key => ColorAt(Distance(key.Column, key.Row, origin.Column, origin.Row), context)).ToArray();
    }

    private RgbColor ColorAt(double distance, EffectFrameContext context)
    {
        var brightest = 0.0;
        var hue = latestHue;
        foreach (var ripple in ripples)
        {
            var age = (context.Time - ripple.StartedAt).TotalSeconds;
            var ringIntensity = Math.Max(0, 1 - Math.Abs(distance - age * ColumnsPerSecond) / RingWidth);
            var intensity = ringIntensity * (1 - age / RippleLifetime.TotalSeconds);
            if (intensity > brightest)
            {
                (brightest, hue) = (intensity, ripple.Hue);
            }
        }

        return context.OverBackground(context.ToneAtPhase(hue), Math.Max(brightest, context.Audio.Bass * BassGlow));
    }

    private static double Distance(int column, int row, int originColumn, int originRow) =>
        Math.Sqrt(Math.Pow(column - originColumn, 2) + Math.Pow(row - originRow, 2));

    private sealed record Ripple(TimeSpan StartedAt, double Hue);
}
