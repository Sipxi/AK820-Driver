using Ak820Driver.Core.Lighting;

namespace Ak820Driver.Effects.Music;

/// <summary>
/// Random keys flash and fade like sparks; the more treble, the more sparks. A beat throws a burst.
/// </summary>
/// <param name="random">Source of randomness; pass a seeded one for repeatable output.</param>
public sealed class SparkleEffect(Random random) : IFrameEffect, IDrawsOwnBackground
{
    private const double MaxSparksPerSecond = 120;
    private const int SparksPerBeat = 10;
    private const double SparkHue = 210;
    private static readonly TimeSpan SparkFade = TimeSpan.FromMilliseconds(350);

    private double[] intensities = [];
    private double pendingSparks;

    /// <summary>Sparkle with a time-seeded random source.</summary>
    public SparkleEffect()
        : this(new Random())
    {
    }

    /// <inheritdoc />
    public string Name => "sparkle";

    /// <inheritdoc />
    public RgbColor[] Render(EffectFrameContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var keyCount = context.Layout.Keys.Count;
        if (intensities.Length != keyCount)
        {
            intensities = new double[keyCount];
        }

        FadeAll(context.Elapsed);
        pendingSparks += Treble(context.Audio.Bands) * MaxSparksPerSecond * context.Elapsed.TotalSeconds;
        pendingSparks += context.Audio.IsBeat ? SparksPerBeat : 0;
        for (; pendingSparks >= 1; pendingSparks--)
        {
            intensities[random.Next(keyCount)] = 1;
        }

        return intensities.Select(intensity => context.OverBackground(SparkTone(context, intensity), intensity)).ToArray();
    }

    // Fresh sparks are the palette's hottest tone and cool toward its low end as they fade.
    private static RgbColor SparkTone(EffectFrameContext context, double intensity) => context.Colors.CyclesThroughRainbow
        ? RgbColor.FromHsv(SparkHue, 1 - intensity * 0.8, context.ToneBrightness)
        : context.ToneAtLevel(intensity);

    private void FadeAll(TimeSpan elapsed)
    {
        var decay = Math.Exp(-elapsed.TotalSeconds / SparkFade.TotalSeconds);
        for (var position = 0; position < intensities.Length; position++)
        {
            intensities[position] *= decay;
        }
    }

    private static double Treble(IReadOnlyList<float> bands) =>
        bands.Count == 0 ? 0 : bands.Skip(bands.Count * 2 / 3).DefaultIfEmpty(0).Average();
}
