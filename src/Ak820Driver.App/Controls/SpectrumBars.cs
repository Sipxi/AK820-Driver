using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Ak820Driver.App.Controls;

/// <summary>A small live spectrum: one rounded bar per band, 0..1.</summary>
public sealed class SpectrumBars : Control
{
    public static readonly StyledProperty<IReadOnlyList<float>?> BandsProperty =
        AvaloniaProperty.Register<SpectrumBars, IReadOnlyList<float>?>(nameof(Bands));

    public static readonly StyledProperty<IBrush?> BarBrushProperty =
        AvaloniaProperty.Register<SpectrumBars, IBrush?>(nameof(BarBrush));

    public static readonly StyledProperty<IBrush?> TrackBrushProperty =
        AvaloniaProperty.Register<SpectrumBars, IBrush?>(nameof(TrackBrush));

    private const double BarGapShare = 0.35;

    static SpectrumBars()
    {
        AffectsRender<SpectrumBars>(BandsProperty, BarBrushProperty, TrackBrushProperty);
    }

    public IReadOnlyList<float>? Bands
    {
        get => GetValue(BandsProperty);
        set => SetValue(BandsProperty, value);
    }

    public IBrush? BarBrush
    {
        get => GetValue(BarBrushProperty);
        set => SetValue(BarBrushProperty, value);
    }

    public IBrush? TrackBrush
    {
        get => GetValue(TrackBrushProperty);
        set => SetValue(TrackBrushProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if (Bands is not { Count: > 0 } bands)
        {
            return;
        }

        var slot = Bounds.Width / bands.Count;
        var barWidth = slot * (1 - BarGapShare);
        var radius = barWidth / 2;
        for (var band = 0; band < bands.Count; band++)
        {
            var left = band * slot + (slot - barWidth) / 2;
            context.DrawRectangle(TrackBrush, null, new Rect(left, 0, barWidth, Bounds.Height), radius, radius);
            var height = Math.Max(barWidth, Math.Clamp(bands[band], 0, 1) * Bounds.Height);
            context.DrawRectangle(BarBrush, null, new Rect(left, Bounds.Height - height, barWidth, height), radius, radius);
        }
    }
}
