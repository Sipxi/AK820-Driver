using KeyPulse.Core.Audio;
using KeyPulse.Core.Layouts;
using KeyPulse.Effects;

namespace KeyPulse.Effects.Tests;

internal static class TestFrames
{
    public static readonly TimeSpan FrameTime = TimeSpan.FromMilliseconds(33);

    public static KeyboardLayout AnsiLayout { get; } =
        KeyboardLayout.Load(Path.Combine(AppContext.BaseDirectory, "layouts", "ak820pro-ansi.json"));

    public static AudioFeatures Audio(float[] bands, float bass = 0, bool isBeat = false, bool isSilent = false) =>
        new(bands, Level: bands.DefaultIfEmpty(0).Max(), bass, isBeat, isSilent);

    public static EffectFrameContext Context(AudioFeatures audio) => new(AnsiLayout, audio, TimeSpan.Zero, FrameTime);
}
