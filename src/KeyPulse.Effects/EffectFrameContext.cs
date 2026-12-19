using KeyPulse.Core.Audio;
using KeyPulse.Core.Layouts;

namespace KeyPulse.Effects;

/// <summary>Everything an effect may use to render one frame.</summary>
/// <param name="Layout">The board's lit keys in stream order.</param>
/// <param name="Audio">What the analyzer heard for this frame.</param>
/// <param name="Time">Time since the effect started.</param>
/// <param name="Elapsed">Time since the previous frame.</param>
public sealed record EffectFrameContext(KeyboardLayout Layout, AudioFeatures Audio, TimeSpan Time, TimeSpan Elapsed);
