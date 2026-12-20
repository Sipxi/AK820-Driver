using System.Collections.Concurrent;
using KeyPulse.Core.Layouts;
using KeyPulse.Core.Lighting;

namespace KeyPulse.Effects.Typing;

/// <summary>
/// Every key glows in one color; a pressed key goes dark and fades back in, and its neighbours dim a
/// little less the further away they are. The firmware lists a dark-on-press mode but does nothing
/// with it on firmware 1.20, so KeyPulse draws it over the live stream.
/// </summary>
public sealed class DarkOnPressEffect : IKeyReactiveEffect
{
    // LEDs look nearly full brightness at a quarter of their power, so a key must stay fully dark for
    // a moment and come back on a steep curve, or the press is hard to see (checked on the keyboard).
    private static readonly TimeSpan DarkHold = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan Recovery = TimeSpan.FromMilliseconds(1300);
    private const double RecoveryCurveExponent = 3;
    private const double NeighbourRadius = 3.0;
    private const double NeighbourDepth = 0.9;

    private readonly ConcurrentQueue<int> pendingPresses = new();
    private KeyDimming[] dimming = [];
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
        var keys = context.Layout.Keys;
        if (dimming.Length != keys.Count)
        {
            dimming = Enumerable.Repeat(KeyDimming.None, keys.Count).ToArray();
        }

        for (var position = 0; position < dimming.Length; position++)
        {
            dimming[position] = dimming[position].Aged(context.Elapsed.TotalSeconds);
        }

        while (pendingPresses.TryDequeue(out var pressed))
        {
            if (pressed >= 0 && pressed < keys.Count)
            {
                DimAround(keys, pressed);
            }
        }

        var baseColor = Color;
        return dimming.Select(state => baseColor.Scale(state.LightLevel())).ToArray();
    }

    private void DimAround(IReadOnlyList<LayoutKey> keys, int pressed)
    {
        for (var position = 0; position < keys.Count; position++)
        {
            var depth = position == pressed
                ? 1
                : NeighbourDepth * Math.Max(0, 1 - Distance(keys[pressed], keys[position]) / NeighbourRadius);
            if (depth > dimming[position].CurrentDarkness())
            {
                dimming[position] = new KeyDimming(depth, 0);
            }
        }
    }

    private static double Distance(LayoutKey first, LayoutKey second)
    {
        var horizontal = (first.X + first.Width / 2) - (second.X + second.Width / 2);
        var vertical = first.Y - second.Y;
        return Math.Sqrt(horizontal * horizontal + vertical * vertical);
    }

    /// <summary>How far a key was dimmed and how long ago.</summary>
    private readonly record struct KeyDimming(double Depth, double SecondsSince)
    {
        public static KeyDimming None { get; } = new(0, double.MaxValue);

        public KeyDimming Aged(double seconds) => this with { SecondsSince = SecondsSince + seconds };

        public double LightLevel() => 1 - CurrentDarkness();

        public double CurrentDarkness()
        {
            var recovered = (SecondsSince - DarkHold.TotalSeconds) / Recovery.TotalSeconds;
            return Depth * (1 - Math.Pow(Math.Clamp(recovered, 0, 1), RecoveryCurveExponent));
        }
    }
}
