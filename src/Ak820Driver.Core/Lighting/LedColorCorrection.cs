namespace Ak820Driver.Core.Lighting;

/// <summary>
/// Compensates for LED channels that fade faster than the others when dimmed. A gamma below 1
/// lifts the dim part of a channel; off and full brightness stay as they are.
/// </summary>
/// <param name="RedGamma">Gamma of the red channel, 1 for no change.</param>
/// <param name="BlueGamma">Gamma of the blue channel, 1 for no change.</param>
public sealed record LedColorCorrection(double RedGamma, double BlueGamma)
{
    /// <summary>Leaves every color unchanged.</summary>
    public static LedColorCorrection None { get; } = new(1, 1);

    /// <summary>Corrects one color.</summary>
    /// <param name="color">The intended color.</param>
    /// <returns>The color to send to the LED.</returns>
    public RgbColor Apply(RgbColor color) =>
        new(ApplyGamma(color.Red, RedGamma), color.Green, ApplyGamma(color.Blue, BlueGamma));

    private static byte ApplyGamma(byte channel, double gamma) =>
        (byte)Math.Round(Math.Pow(channel / 255.0, gamma) * 255);
}
