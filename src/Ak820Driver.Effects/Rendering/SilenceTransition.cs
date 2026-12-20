using Ak820Driver.Core.Lighting;

namespace Ak820Driver.Effects.Rendering;

/// <summary>
/// Crossfades between the music effect and the keyboard's own resting lighting, so the board does
/// not snap when music starts or stops. After the fade-out it asks for nothing to be sent, and the
/// keyboard shows its stored effect again.
/// </summary>
/// <param name="restingFrame">What the keyboard shows by itself (its static color, or black when unknown).</param>
/// <param name="fadeIn">Time to blend from the resting frame into the effect.</param>
/// <param name="fadeOut">Time to blend from the last effect frame back to the resting frame.</param>
public sealed class SilenceTransition(IReadOnlyList<RgbColor> restingFrame, TimeSpan fadeIn, TimeSpan fadeOut)
{
    private IReadOnlyList<RgbColor> currentRestingFrame = restingFrame;

    private RgbColor[]? lastEffectFrame;
    private double effectWeight;

    /// <summary>Default timing: a quick 300 ms fade in, a gentler 800 ms fade out.</summary>
    /// <param name="restingFrame">What the keyboard shows by itself.</param>
    /// <returns>The transition.</returns>
    public static SilenceTransition WithDefaults(IReadOnlyList<RgbColor> restingFrame) =>
        new(restingFrame, TimeSpan.FromMilliseconds(300), TimeSpan.FromMilliseconds(800));

    /// <summary>What the keyboard shows by itself; replace it when the stored effect changes.</summary>
    public IReadOnlyList<RgbColor> RestingFrame
    {
        get => Volatile.Read(ref currentRestingFrame);
        set => Volatile.Write(ref currentRestingFrame, value ?? throw new ArgumentNullException(nameof(value)));
    }

    /// <summary>Decides what to send for this tick.</summary>
    /// <param name="effectFrame">The rendered effect, or null while the audio is silent.</param>
    /// <param name="elapsed">Time since the previous tick.</param>
    /// <returns>The frame to send, or null to send nothing.</returns>
    public RgbColor[]? NextFrame(RgbColor[]? effectFrame, TimeSpan elapsed)
    {
        if (effectFrame is not null)
        {
            lastEffectFrame = effectFrame;
            effectWeight = Math.Min(1, effectWeight + Step(elapsed, fadeIn));
            return Blend(effectFrame, effectWeight);
        }

        if (lastEffectFrame is null)
        {
            return null;
        }

        effectWeight -= Step(elapsed, fadeOut);
        if (effectWeight <= 0)
        {
            (lastEffectFrame, effectWeight) = (null, 0);
            return null;
        }

        return Blend(lastEffectFrame, effectWeight);
    }

    private RgbColor[] Blend(RgbColor[] effectFrame, double weight)
    {
        var restingFrame = RestingFrame;
        var blended = new RgbColor[effectFrame.Length];
        for (var position = 0; position < blended.Length; position++)
        {
            var resting = position < restingFrame.Count ? restingFrame[position] : RgbColor.Black;
            blended[position] = Mix(resting, effectFrame[position], weight);
        }

        return blended;
    }

    private static RgbColor Mix(RgbColor from, RgbColor to, double weight) => new(
        (byte)Math.Round(from.Red + (to.Red - from.Red) * weight),
        (byte)Math.Round(from.Green + (to.Green - from.Green) * weight),
        (byte)Math.Round(from.Blue + (to.Blue - from.Blue) * weight));

    private static double Step(TimeSpan elapsed, TimeSpan duration) =>
        duration <= TimeSpan.Zero ? 1 : elapsed.TotalSeconds / duration.TotalSeconds;
}
