using KeyPulse.Core.Audio;
using KeyPulse.Core.Layouts;
using KeyPulse.Core.Lighting;
using KeyPulse.Effects.Music;

namespace KeyPulse.Effects;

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
    /// <summary>The background glow color at its current level.</summary>
    public RgbColor BackgroundGlow => Colors.Background.Scale(Background);

    /// <summary>The palette to draw with.</summary>
    public MusicPalette Colors => Palette ?? MusicPalette.Classic;
}
