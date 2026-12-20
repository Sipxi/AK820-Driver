namespace Ak820Driver.Audio.Analysis;

/// <summary>
/// Normalizes a signal to 0..1 against a reference that jumps up to new peaks and slowly sinks when
/// the music gets quieter, so quiet and loud tracks both use the full brightness range.
/// </summary>
/// <param name="noiseFloor">Lowest reference; keeps near-silence from being amplified into noise.</param>
/// <param name="peakRise">Time constant for following a new peak.</param>
/// <param name="decay">Time constant for sinking toward quieter input.</param>
public sealed class AdaptiveGain(float noiseFloor, TimeSpan peakRise, TimeSpan decay)
{
    private readonly float minimumReference = noiseFloor;
    private float reference = noiseFloor;

    /// <summary>Default tuning: follows peaks in about 50 ms and adapts to quieter music over a few seconds.</summary>
    /// <param name="noiseFloor">Lowest reference.</param>
    /// <returns>The gain.</returns>
    public static AdaptiveGain WithDefaults(float noiseFloor) => new(noiseFloor, TimeSpan.FromMilliseconds(50), TimeSpan.FromSeconds(4));

    /// <summary>Updates the reference and returns the input scaled to 0..1.</summary>
    /// <param name="input">Raw magnitude.</param>
    /// <param name="elapsed">Time since the previous update.</param>
    /// <param name="sensitivity">Multiplier on the result before clamping; 1 is neutral.</param>
    /// <returns>Normalized value.</returns>
    public float Normalize(float input, TimeSpan elapsed, double sensitivity = 1)
    {
        var timeConstant = input > reference ? peakRise : decay;
        reference += (input - reference) * ExponentialSmoother.StepFraction(elapsed, timeConstant);
        reference = Math.Max(reference, minimumReference);
        return Math.Clamp((float)(input / reference * sensitivity), 0f, 1f);
    }
}
