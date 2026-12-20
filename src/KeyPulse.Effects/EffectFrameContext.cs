using KeyPulse.Core.Audio;
using KeyPulse.Core.Layouts;
using KeyPulse.Effects.Music;

namespace KeyPulse.Effects;

/// <summary>Everything an effect may use to render one frame.</summary>
/// <param name="Layout">The board's lit keys in stream order.</param>
/// <param name="Audio">What the analyzer heard for this frame.</param>
/// <param name="Time">Time since the effect started.</param>
/// <param name="Elapsed">Time since the previous frame.</param>
/// <param name="Palette">Colors to draw with; <see cref="MusicPalette.Classic"/> when null.</param>
public sealed record EffectFrameContext(KeyboardLayout Layout, AudioFeatures Audio, TimeSpan Time, TimeSpan Elapsed, MusicPalette? Palette = null)
{
    /// <summary>The palette to draw with.</summary>
    public MusicPalette Colors => Palette ?? MusicPalette.Classic;
}
