using Ak820Driver.Core.Audio;
using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;
using Ak820Driver.Effects.Music;

namespace Ak820Driver.Effects;

/// <summary>Everything an effect may use to render one frame.</summary>
/// <param name="Layout">The board's lit keys in stream order.</param>
/// <param name="Audio">What the analyzer heard for this frame.</param>
/// <param name="Time">Time since the effect started.</param>
/// <param name="Elapsed">Time since the previous frame.</param>
/// <param name="Palette">Colors to draw with; <see cref="MusicPalette.Classic"/> when null.</param>
/// <param name="Background">Background glow level, 0..1, for effects that blend it themselves.</param>
public sealed record EffectFrameContext(
    KeyboardLayout Layout, AudioFeatures Audio, TimeSpan Time, TimeSpan Elapsed, MusicPalette? Palette = null, double Background = 0)
{
    /// <summary>At full background, tones use only this lower share of the palette.</summary>
    private const double ToneRangeAtFullBackground = 0.35;

    /// <summary>At full background, tones are dimmed to this share.</summary>
    private const double ToneBrightnessAtFullBackground = 0.45;

    /// <summary>The background glow color at its current level.</summary>
    public RgbColor BackgroundGlow => Colors.Background is { } glow ? glow.Scale(ClampedBackground) : RgbColor.Black;

    private double ClampedBackground => Colors.HasBackground ? Math.Clamp(Background, 0, 1) : 0;

    private double ToneRange => 1 - (1 - ToneRangeAtFullBackground) * ClampedBackground;

    /// <summary>How bright effect tones are drawn, given the palette and the background level.</summary>
    public double ToneBrightness => Colors.ToneBrightness * (1 - (1 - ToneBrightnessAtFullBackground) * ClampedBackground);

    /// <summary>
    /// A palette tone for drawing over the background: the brighter the background, the deeper and
    /// darker the tone, so the effect stays readable on top of it.
    /// </summary>
    /// <param name="level">0 = low end of the palette, 1 = high end.</param>
    /// <returns>The tone.</returns>
    public RgbColor ToneAtLevel(double level) => Colors.AtLevel(Math.Clamp(level, 0, 1) * ToneRange).Scale(ToneBrightness);

    /// <summary>A cycling palette tone (rainbow or back and forth along the gradient), adjusted for the background.</summary>
    /// <param name="hueDegrees">The effect's running hue angle.</param>
    /// <returns>The tone.</returns>
    public RgbColor ToneAtPhase(double hueDegrees)
    {
        if (Colors.CyclesThroughRainbow)
        {
            return Colors.AtPhase(hueDegrees).Scale(ToneBrightness);
        }

        var phase = (hueDegrees % 360 + 360) % 360 / 180;
        return ToneAtLevel(phase <= 1 ? phase : 2 - phase);
    }

    /// <summary>Draws a tone over the background glow.</summary>
    /// <param name="tone">The effect color at full strength.</param>
    /// <param name="strength">How much of the key the effect covers, 0..1.</param>
    /// <returns>The key color.</returns>
    public RgbColor OverBackground(RgbColor tone, double strength) => RgbColor.Mix(BackgroundGlow, tone, strength);

    /// <summary>The palette to draw with.</summary>
    public MusicPalette Colors => Palette ?? MusicPalette.Classic;
}
