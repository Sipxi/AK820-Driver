using Ak820Driver.Core.Audio;
using Ak820Driver.Core.Layouts;
using Ak820Driver.Effects;

namespace Ak820Driver.Effects.Tests;

internal static class TestFrames
{
    public static readonly TimeSpan FrameTime = TimeSpan.FromMilliseconds(33);

    public static KeyboardLayout AnsiLayout => KnownLayouts.Ak820ProAnsi;

    public static AudioFeatures Audio(float[] bands, float bass = 0, bool isBeat = false, bool isSilent = false) =>
        new(bands, Level: bands.DefaultIfEmpty(0).Max(), bass, isBeat, isSilent);

    public static EffectFrameContext Context(AudioFeatures audio) => new(AnsiLayout, audio, TimeSpan.Zero, FrameTime);
}
