using Ak820Driver.Core.Lighting;

namespace Ak820Driver.Effects.Live;

/// <summary>Shows load as bars: CPU on the F-row, memory on the digits, GPU on Q to P. Green is low, red is high.</summary>
/// <param name="latestLoad">Returns the newest measurement.</param>
public sealed class SystemMonitorEffect(Func<SystemLoad> latestLoad) : IFrameEffect
{
    private const double SmoothingSeconds = 0.35;
    private const double LowLoadHue = 120;

    private double processor;
    private double memory;
    private double graphics;

    /// <inheritdoc />
    public string Name => "monitor";

    /// <inheritdoc />
    public RgbColor[] Render(EffectFrameContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        var load = latestLoad();
        var approach = 1 - Math.Exp(-context.Elapsed.TotalSeconds / SmoothingSeconds);
        processor += (load.Processor - processor) * approach;
        memory += (load.Memory - memory) * approach;
        graphics += ((load.Graphics ?? 0) - graphics) * approach;

        var frame = new RgbColor[context.Layout.Keys.Count];
        DrawBar(frame, KeyBar.FromNames(context.Layout, KeyRows.Function), processor);
        DrawBar(frame, KeyBar.FromNames(context.Layout, KeyRows.Digits), memory);
        DrawBar(frame, KeyBar.FromNames(context.Layout, KeyRows.TopLetters), graphics);
        return frame;
    }

    private static void DrawBar(RgbColor[] frame, KeyBar bar, double level)
    {
        for (var index = 0; index < bar.Positions.Count; index++)
        {
            var color = RgbColor.FromHsv(LowLoadHue * (1 - bar.PlaceOf(index)), 1, 1);
            frame[bar.Positions[index]] = color.Scale(bar.FillOf(index, level));
        }
    }
}
