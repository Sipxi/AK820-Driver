using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using KeyPulse.Core.Layouts;
using KeyPulse.Core.Lighting;

namespace KeyPulse.App.Controls;

/// <summary>
/// Draws the board with every key in the color it currently shows. With <see cref="KeyPaintCommand"/>
/// set it doubles as a paint surface: clicking or dragging over keys runs the command with the key's
/// position in layout order.
/// </summary>
public sealed class KeyboardPreview : Control
{
    public static readonly StyledProperty<KeyboardLayout?> LayoutProperty =
        AvaloniaProperty.Register<KeyboardPreview, KeyboardLayout?>(nameof(Layout));

    public static readonly StyledProperty<IReadOnlyList<RgbColor>?> FrameProperty =
        AvaloniaProperty.Register<KeyboardPreview, IReadOnlyList<RgbColor>?>(nameof(Frame));

    public static readonly StyledProperty<IBrush?> KeyBrushProperty =
        AvaloniaProperty.Register<KeyboardPreview, IBrush?>(nameof(KeyBrush));

    public static readonly StyledProperty<ICommand?> KeyPaintCommandProperty =
        AvaloniaProperty.Register<KeyboardPreview, ICommand?>(nameof(KeyPaintCommand));

    private const double KeyGap = 0.12;
    private int lastPaintedPosition = -1;
    private const double KeyCornerRadius = 0.18;

    static KeyboardPreview()
    {
        AffectsRender<KeyboardPreview>(LayoutProperty, FrameProperty, KeyBrushProperty);
        AffectsMeasure<KeyboardPreview>(LayoutProperty);
    }

    public KeyboardLayout? Layout
    {
        get => GetValue(LayoutProperty);
        set => SetValue(LayoutProperty, value);
    }

    /// <summary>Colors in layout order; null shows unlit keys.</summary>
    public IReadOnlyList<RgbColor>? Frame
    {
        get => GetValue(FrameProperty);
        set => SetValue(FrameProperty, value);
    }

    /// <summary>Fill of unlit keys.</summary>
    public IBrush? KeyBrush
    {
        get => GetValue(KeyBrushProperty);
        set => SetValue(KeyBrushProperty, value);
    }

    /// <summary>Run with the layout position of each key the pointer paints over.</summary>
    public ICommand? KeyPaintCommand
    {
        get => GetValue(KeyPaintCommandProperty);
        set => SetValue(KeyPaintCommandProperty, value);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (KeyPaintCommand is not null && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            lastPaintedPosition = -1;
            e.Pointer.Capture(this);
            PaintAt(e.GetPosition(this));
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (KeyPaintCommand is not null && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            PaintAt(e.GetPosition(this));
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        e.Pointer.Capture(null);
        lastPaintedPosition = -1;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        if (Layout is null)
        {
            return default;
        }

        var (columns, rows) = GridSize(Layout);
        var width = double.IsInfinity(availableSize.Width) ? columns * 40 : availableSize.Width;
        return new Size(width, width * rows / columns);
    }

    public override void Render(DrawingContext context)
    {
        if (Layout is not { } layout)
        {
            return;
        }

        var unit = UnitSize(layout);
        for (var position = 0; position < layout.Keys.Count; position++)
        {
            var rectangle = KeyRectangle(layout, layout.Keys[position], unit);
            context.DrawRectangle(FillFor(position), null, rectangle, KeyCornerRadius * unit, KeyCornerRadius * unit);
        }
    }

    private void PaintAt(Point point)
    {
        if (Layout is not { } layout)
        {
            return;
        }

        var unit = UnitSize(layout);
        for (var position = 0; position < layout.Keys.Count; position++)
        {
            if (position != lastPaintedPosition && KeyRectangle(layout, layout.Keys[position], unit).Contains(point))
            {
                lastPaintedPosition = position;
                if (KeyPaintCommand?.CanExecute(position) == true)
                {
                    KeyPaintCommand.Execute(position);
                }

                return;
            }
        }
    }

    private double UnitSize(KeyboardLayout layout)
    {
        var (columns, rows) = GridSize(layout);
        return Math.Min(Bounds.Width / columns, Bounds.Height / rows);
    }

    private static Rect KeyRectangle(KeyboardLayout layout, LayoutKey key, double unit) => new(
        (key.Column + KeyGap / 2) * unit,
        (key.Row + KeyGap / 2) * unit,
        (WidthInUnits(layout, key) - KeyGap) * unit,
        (1 - KeyGap) * unit);

    private IBrush? FillFor(int position)
    {
        if (Frame is not { } frame || position >= frame.Count || frame[position] == RgbColor.Black)
        {
            return KeyBrush;
        }

        var color = frame[position];
        return new SolidColorBrush(Color.FromRgb(color.Red, color.Green, color.Blue));
    }

    /// <summary>A key spans up to the next key in its row, so wide keys (Shift, Space) look wide.</summary>
    private static double WidthInUnits(KeyboardLayout layout, LayoutKey key)
    {
        var nextColumn = layout.Keys
            .Where(other => other.Row == key.Row && other.Column > key.Column)
            .Select(other => (int?)other.Column)
            .Min();
        return nextColumn is { } next ? next - key.Column : 1;
    }

    private static (int Columns, int Rows) GridSize(KeyboardLayout layout) =>
        (layout.Keys.Max(key => key.Column) + 1, layout.Keys.Max(key => key.Row) + 1);
}
