namespace Ak820Driver.Audio.Analysis;

/// <summary>
/// Follows a value with separate rise and fall speeds: a fast attack keeps hits snappy,
/// a slower release lets lights fade instead of flicker.
/// </summary>
/// <param name="attack">Time constant while the input rises.</param>
/// <param name="release">Time constant while the input falls.</param>
public sealed class ExponentialSmoother(TimeSpan attack, TimeSpan release)
{
    /// <summary>Time constant while the input falls; may be changed between updates.</summary>
    public TimeSpan Release { get; set; } = release;

    /// <summary>The smoothed value.</summary>
    public float Value { get; private set; }

    /// <summary>Moves toward the input by the time that passed since the last update.</summary>
    /// <param name="input">The new raw value.</param>
    /// <param name="elapsed">Time since the previous update.</param>
    /// <returns>The new smoothed value.</returns>
    public float Update(float input, TimeSpan elapsed)
    {
        var timeConstant = input > Value ? attack : Release;
        Value += (input - Value) * StepFraction(elapsed, timeConstant);
        return Value;
    }

    /// <summary>Share of the remaining distance covered in <paramref name="elapsed"/>.</summary>
    internal static float StepFraction(TimeSpan elapsed, TimeSpan timeConstant) =>
        timeConstant <= TimeSpan.Zero ? 1f : (float)(1 - Math.Exp(-elapsed.TotalSeconds / timeConstant.TotalSeconds));
}
