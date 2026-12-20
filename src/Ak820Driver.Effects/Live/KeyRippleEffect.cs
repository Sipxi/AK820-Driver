using System.Collections.Concurrent;
using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;

namespace Ak820Driver.Effects.Live;

/// <summary>A ring of light spreads from every pressed key. Only key positions are used, and only until the ring fades.</summary>
public sealed class KeyRippleEffect : IFrameEffect
{
    private const double KeysPerSecond = 13;
    private const double RingWidth = 1.2;
    private const double HueStepPerPress = 25;
    private const int MaximumRipples = 24;
    private static readonly TimeSpan RippleLifetime = TimeSpan.FromMilliseconds(900);

    private readonly ConcurrentQueue<int> newPresses = new();
    private readonly List<Ripple> ripples = [];
    private double latestHue = 200;

    /// <inheritdoc />
    public string Name => "ripples";

    /// <summary>Starts a ring at a key; safe to call from another thread.</summary>
    /// <param name="position">The key's position in the layout.</param>
    public void Press(int position) => newPresses.Enqueue(position);

    /// <inheritdoc />
    public RgbColor[] Render(EffectFrameContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var keys = context.Layout.Keys;
        while (newPresses.TryDequeue(out var position))
        {
            latestHue += HueStepPerPress;
            ripples.Add(new Ripple(keys[position], context.Time, latestHue));
        }

        ripples.RemoveAll(ripple => context.Time - ripple.StartedAt > RippleLifetime);
        if (ripples.Count > MaximumRipples)
        {
            ripples.RemoveRange(0, ripples.Count - MaximumRipples);
        }

        return keys.Select(key => ColorAt(key, context)).ToArray();
    }

    private RgbColor ColorAt(LayoutKey key, EffectFrameContext context)
    {
        var brightest = 0.0;
        var hue = 0.0;
        foreach (var ripple in ripples)
        {
            var age = context.Time - ripple.StartedAt;
            var distance = Math.Sqrt(Math.Pow(key.CenterX - ripple.Origin.CenterX, 2) + Math.Pow(key.CenterY - ripple.Origin.CenterY, 2));
            var ring = Math.Max(0, 1 - Math.Abs(distance - age.TotalSeconds * KeysPerSecond) / RingWidth);
            var intensity = ring * (1 - age / RippleLifetime);
            if (intensity > brightest)
            {
                (brightest, hue) = (intensity, ripple.Hue);
            }
        }

        return brightest > 0 ? context.Colors.AtPhase(hue).Scale(brightest) : RgbColor.Black;
    }

    private sealed record Ripple(LayoutKey Origin, TimeSpan StartedAt, double Hue);
}
