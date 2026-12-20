using Ak820Driver.Core.Lighting;
using Ak820Driver.Effects.Music;

namespace Ak820Driver.Effects.Tests.Music;

public sealed class SpectrumColumnsEffectTests
{
    private readonly SpectrumColumnsEffect effect = new();

    [Fact]
    public void Silence_renders_every_key_dark()
    {
        var frame = effect.Render(TestFrames.Context(TestFrames.Audio(new float[16])));

        Assert.Equal(TestFrames.AnsiLayout.Keys.Count, frame.Length);
        Assert.All(frame, color => Assert.Equal(RgbColor.Black, color));
    }

    [Fact]
    public void Full_bass_band_lights_the_whole_left_column_and_nothing_on_the_right()
    {
        var bands = new float[16];
        bands[0] = 1;

        var frame = effect.Render(TestFrames.Context(TestFrames.Audio(bands)));

        var keys = TestFrames.AnsiLayout.Keys;
        Assert.All(keys.Select((key, position) => (key, color: frame[position])).Where(entry => entry.key.Column == 0),
            entry => Assert.NotEqual(RgbColor.Black, entry.color));
        Assert.All(keys.Select((key, position) => (key, color: frame[position])).Where(entry => entry.key.Column >= 3),
            entry => Assert.Equal(RgbColor.Black, entry.color));
    }

    [Fact]
    public void Half_height_lights_only_the_bottom_rows_green_side_up()
    {
        var bands = Enumerable.Repeat(0.5f, 16).ToArray();

        var frame = effect.Render(TestFrames.Context(TestFrames.Audio(bands)));

        var keys = TestFrames.AnsiLayout.Keys;
        var escape = frame[TestFrames.AnsiLayout.IndexOf("Esc")];
        var leftControl = frame[TestFrames.AnsiLayout.IndexOf("L-Ctrl")];
        Assert.Equal(RgbColor.Black, escape);
        Assert.True(leftControl.Green > leftControl.Red);
        Assert.Equal(keys.Count(key => key.Row >= 3), frame.Count(color => color != RgbColor.Black));
    }
}
