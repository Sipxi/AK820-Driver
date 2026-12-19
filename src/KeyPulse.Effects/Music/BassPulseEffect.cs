using KeyPulse.Core.Lighting;

namespace KeyPulse.Effects.Music;

/// <summary>
/// The whole board breathes with the bass and flashes on each beat. The hue drifts slowly and is
/// pushed along by the highs, so busy tracks cycle colors faster.
/// </summary>
public sealed class BassPulseEffect : IFrameEffect
{
    private const double BaseHueDegreesPerSecond = 12;
    private const double HighsHueDegreesPerSecond = 90;
    private const double BeatHueJump = 25;
    private const double MinimumBrightness = 0.08;
    private static readonly TimeSpan FlashDecay = TimeSpan.FromMilliseconds(250);

    private double hue;
    private double flash;

    /// <inheritdoc />
    public string Name => "bass";

    /// <inheritdoc />
    public RgbColor[] Render(EffectFrameContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var audio = context.Audio;
        var seconds = context.Elapsed.TotalSeconds;

        hue += (BaseHueDegreesPerSecond + HighsHueDegreesPerSecond * Highs(audio.Bands)) * seconds;
        flash *= Math.Exp(-seconds / FlashDecay.TotalSeconds);
        if (audio.IsBeat)
        {
            flash = 1;
            hue += BeatHueJump;
        }

        var brightness = audio.IsSilent ? 0 : Math.Max(MinimumBrightness, Math.Max(audio.Bass, flash));
        var color = RgbColor.FromHsv(hue, 1 - 0.4 * flash, brightness);
        return Enumerable.Repeat(color, context.Layout.Keys.Count).ToArray();
    }

    private static double Highs(IReadOnlyList<float> bands) =>
        bands.Count == 0 ? 0 : bands.Skip(bands.Count * 2 / 3).DefaultIfEmpty(0).Average();
}
