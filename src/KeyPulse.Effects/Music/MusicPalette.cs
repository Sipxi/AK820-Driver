using KeyPulse.Core.Lighting;

namespace KeyPulse.Effects.Music;

/// <summary>
/// The colors music effects draw with: a gradient from quiet to loud, how colors cycle over time,
/// the background glow and spark colors.
/// </summary>
/// <param name="Name">Stable name used in settings.</param>
/// <param name="Title">Name shown in the app.</param>
/// <param name="Gradient">Colors from low (quiet, bottom, center) to high (loud, top, edge).</param>
/// <param name="CyclesThroughRainbow">Time-based effects walk the whole hue wheel instead of the gradient.</param>
/// <param name="Background">Color of the background glow behind the effect.</param>
public sealed record MusicPalette(string Name, string Title, IReadOnlyList<RgbColor> Gradient, bool CyclesThroughRainbow, RgbColor Background)
{
    /// <summary>Bright, rainbow colors: green to yellow to red, sparks in icy blue.</summary>
    public static MusicPalette Classic { get; } = new(
        "classic",
        "Classic",
        [new(0x00, 0xFF, 0x00), new(0xFF, 0xFF, 0x00), new(0xFF, 0x00, 0x00)],
        CyclesThroughRainbow: true,
        Background: new RgbColor(0x30, 0x50, 0xFF));

    /// <summary>Warm and calm: deep amber through orange to peach cream.</summary>
    public static MusicPalette Lofi { get; } = new(
        "lofi",
        "Lo-fi",
        [new(0x8A, 0x2A, 0x08), new(0xD9, 0x54, 0x1A), new(0xFF, 0x8A, 0x2E), new(0xFF, 0xC0, 0x7A)],
        CyclesThroughRainbow: false,
        Background: new RgbColor(0xFF, 0x5A, 0x10));

    /// <summary>Every palette, default first.</summary>
    public static IReadOnlyList<MusicPalette> All { get; } = [Classic, Lofi];

    /// <summary>Finds a palette by name, falling back to <see cref="Classic"/>.</summary>
    /// <param name="name">Stored palette name.</param>
    /// <returns>The palette.</returns>
    public static MusicPalette Find(string? name) => All.FirstOrDefault(palette => palette.Name == name) ?? Classic;

    /// <summary>Color at a point of the gradient.</summary>
    /// <param name="level">0 = low end, 1 = high end.</param>
    /// <returns>The interpolated color.</returns>
    public RgbColor AtLevel(double level)
    {
        var position = Math.Clamp(level, 0, 1) * (Gradient.Count - 1);
        var lower = (int)Math.Floor(position);
        var upper = Math.Min(lower + 1, Gradient.Count - 1);
        return Mix(Gradient[lower], Gradient[upper], position - lower);
    }

    /// <summary>Color for time-based cycling, such as the bass pulse drifting or ripples changing color.</summary>
    /// <param name="hueDegrees">The effect's running hue angle.</param>
    /// <returns>A rainbow hue, or a point travelling back and forth along the gradient.</returns>
    public RgbColor AtPhase(double hueDegrees)
    {
        if (CyclesThroughRainbow)
        {
            return RgbColor.FromHsv(hueDegrees, 1, 1);
        }

        var phase = (hueDegrees % 360 + 360) % 360 / 180;
        return AtLevel(phase <= 1 ? phase : 2 - phase);
    }

    /// <summary>Color of a spark that has faded to the given intensity.</summary>
    /// <param name="intensity">1 = fresh, 0 = gone.</param>
    /// <returns>The spark color, already dimmed.</returns>
    public RgbColor Spark(double intensity) => CyclesThroughRainbow
        ? RgbColor.FromHsv(210, 1 - intensity * 0.8, intensity)
        : AtLevel(intensity).Scale(intensity);

    private static RgbColor Mix(RgbColor from, RgbColor to, double weight) => new(
        (byte)Math.Round(from.Red + (to.Red - from.Red) * weight),
        (byte)Math.Round(from.Green + (to.Green - from.Green) * weight),
        (byte)Math.Round(from.Blue + (to.Blue - from.Blue) * weight));
}
