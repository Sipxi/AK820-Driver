using System.Collections.Concurrent;
using KeyPulse.Core.Lighting;

namespace KeyPulse.Effects.Typing;

/// <summary>
/// Every key glows in one color; a pressed key goes dark and fades back in. The firmware lists this
/// mode but does nothing with it on firmware 1.20, so KeyPulse draws it over the live stream.
/// </summary>
public sealed class DarkOnPressEffect : IKeyReactiveEffect
{
    private static readonly TimeSpan Recovery = TimeSpan.FromMilliseconds(700);

    private readonly ConcurrentQueue<int> pendingPresses = new();
    private double[] lightLevels = [];
    private RgbColor color = new(0xFF, 0x4D, 0x00);

    /// <inheritdoc />
    public string Name => "dark-on-press";

    /// <summary>The color keys glow in; safe to change from any thread.</summary>
    public RgbColor Color
    {
        get => color;
        set => color = value;
    }

    /// <inheritdoc />
    public void OnKeyPressed(int layoutPosition) => pendingPresses.Enqueue(layoutPosition);

    /// <inheritdoc />
    public RgbColor[] Render(EffectFrameContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var keyCount = context.Layout.Keys.Count;
        if (lightLevels.Length != keyCount)
        {
            lightLevels = Enumerable.Repeat(1.0, keyCount).ToArray();
        }

        var step = context.Elapsed.TotalSeconds / Recovery.TotalSeconds;
        for (var position = 0; position < keyCount; position++)
        {
            lightLevels[position] = Math.Min(1, lightLevels[position] + step);
        }

        while (pendingPresses.TryDequeue(out var pressed))
        {
            if (pressed >= 0 && pressed < keyCount)
            {
                lightLevels[pressed] = 0;
            }
        }

        var baseColor = Color;
        return lightLevels.Select(level => baseColor.Scale(EaseIn(level))).ToArray();
    }

    // Stays dark briefly, then brightens quickly: reads as a clear "tap" rather than a slow dim.
    private static double EaseIn(double level) => level * level;
}
