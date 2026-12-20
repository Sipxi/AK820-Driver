using System.Globalization;
using System.Windows.Input;
using Ak820Driver.Core.Layouts;
using Ak820Driver.Core.Lighting;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;

namespace Ak820Driver.App.Controls;

/// <summary>
/// Draws the board as it physically looks, every key in the color it currently shows, with its
/// legend. With <see cref="KeyPaintCommand"/> set it doubles as a paint surface: clicking or dragging
/// over keys runs the command with a <see cref="KeyPaintRequest"/>.
/// </summary>
public sealed class KeyboardPreview : Control
{
    public static readonly StyledProperty<KeyboardLayout?> LayoutProperty =
        AvaloniaProperty.Register<KeyboardPreview, KeyboardLayout?>(nameof(Layout));

    public static readonly StyledProperty<IReadOnlyList<RgbColor>?> FrameProperty =
        AvaloniaProperty.Register<KeyboardPreview, IReadOnlyList<RgbColor>?>(nameof(Frame));

    public static readonly StyledProperty<IBrush?> KeyBrushProperty =
        AvaloniaProperty.Register<KeyboardPreview, IBrush?>(nameof(KeyBrush));

    public static readonly StyledProperty<IBrush?> PlateBrushProperty =
        AvaloniaProperty.Register<KeyboardPreview, IBrush?>(nameof(PlateBrush));

    public static readonly StyledProperty<IBrush?> LabelBrushProperty =
        AvaloniaProperty.Register<KeyboardPreview, IBrush?>(nameof(LabelBrush));

    public static readonly StyledProperty<ICommand?> KeyPaintCommandProperty =
        AvaloniaProperty.Register<KeyboardPreview, ICommand?>(nameof(KeyPaintCommand));

    private const double KeyGap = 0.1;
    private const double KeyCornerRadius = 0.16;
    private const double PlatePadding = 0.3;
    private const double LabelSize = 0.27;
    private const double SmallestReadableFontSize = 4;
    private static readonly Typeface LabelTypeface = new("Inter", FontStyle.Normal, FontWeight.Medium);
    private static readonly IBrush DarkLabel = new SolidColorBrush(Color.FromRgb(0x2A, 0x20, 0x1B));
    private static readonly IBrush LightLabel = new SolidColorBrush(Color.FromRgb(0xFF, 0xF8, 0xF0));
    private static readonly IBrush ScreenBrush = new SolidColorBrush(Color.FromRgb(0x14, 0x10, 0x0E));

    private int lastPaintedPosition = -1;

    static KeyboardPreview()
    {
        AffectsRender<KeyboardPreview>(LayoutProperty, FrameProperty, KeyBrushProperty, PlateBrushProperty, LabelBrushProperty);
        AffectsMeasure<KeyboardPreview>(LayoutProperty);
    }

    public KeyboardLayout? Layout
    {
        get => GetValue(LayoutProperty);
        set => SetValue(LayoutProperty, value);
    }

    /// <summary>Colors in layout order; null or black shows unlit keys.</summary>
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

    /// <summary>The case under the keys.</summary>
    public IBrush? PlateBrush
    {
        get => GetValue(PlateBrushProperty);
        set => SetValue(PlateBrushProperty, value);
    }

    /// <summary>Legend color on unlit keys.</summary>
    public IBrush? LabelBrush
    {
        get => GetValue(LabelBrushProperty);
        set => SetValue(LabelBrushProperty, value);
    }

    /// <summary>Run with a <see cref="KeyPaintRequest"/> for each key the pointer paints over.</summary>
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
            PaintAt(e.GetPosition(this), startsStroke: true);
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (KeyPaintCommand is not null && e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
        {
            PaintAt(e.GetPosition(this), startsStroke: lastPaintedPosition < 0);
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
        if (Layout is not { } layout)
        {
            return default;
        }

        var (width, height) = BoardSize(layout);
        var measuredWidth = double.IsInfinity(availableSize.Width) ? width * 40 : availableSize.Width;
        return new Size(measuredWidth, measuredWidth * height / width);
    }

    public override void Render(DrawingContext context)
    {
        if (Layout is not { } layout)
        {
            return;
        }

        var unit = UnitSize(layout);
        if (unit <= 0)
        {
            return;
        }

        var (width, height) = BoardSize(layout);
        context.DrawRectangle(PlateBrush, null, new Rect(0, 0, width * unit, height * unit), 0.45 * unit, 0.45 * unit);

        if (layout.Screen is { } screen)
        {
            var screenRectangle = ToRectangle(screen.X, screen.Y, screen.Width, screen.Height, unit);
            context.DrawRectangle(ScreenBrush, null, screenRectangle, KeyCornerRadius * unit, KeyCornerRadius * unit);
        }

        for (var position = 0; position < layout.Keys.Count; position++)
        {
            DrawKey(context, layout.Keys[position], ColorAt(position), unit);
        }
    }

    private void DrawKey(DrawingContext context, LayoutKey key, RgbColor? litColor, double unit)
    {
        var rectangle = KeyRectangle(key, unit);
        IBrush? fill = litColor is { } color ? new SolidColorBrush(Color.FromRgb(color.Red, color.Green, color.Blue)) : KeyBrush;
        context.DrawRectangle(fill, null, rectangle, KeyCornerRadius * unit, KeyCornerRadius * unit);

        if (string.IsNullOrEmpty(key.Label))
        {
            return;
        }

        var labelBrush = litColor is { } lit ? (IsLight(lit) ? DarkLabel : LightLabel) : LabelBrush;
        var fontSize = (key.Label.Length > 4 ? LabelSize * 0.82 : LabelSize) * unit;
        if (fontSize < SmallestReadableFontSize)
        {
            return;
        }

        var text = new FormattedText(key.Label, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, LabelTypeface, fontSize, labelBrush);
        context.DrawText(text, new Point(rectangle.X + 0.14 * unit, rectangle.Y + 0.1 * unit));
    }

    private RgbColor? ColorAt(int position) =>
        Frame is { } frame && position < frame.Count && frame[position] != RgbColor.Black ? frame[position] : null;

    private void PaintAt(Point point, bool startsStroke)
    {
        if (Layout is not { } layout)
        {
            return;
        }

        var unit = UnitSize(layout);
        for (var position = 0; position < layout.Keys.Count; position++)
        {
            if (position != lastPaintedPosition && KeyRectangle(layout.Keys[position], unit).Contains(point))
            {
                lastPaintedPosition = position;
                var request = new KeyPaintRequest(position, startsStroke);
                if (KeyPaintCommand?.CanExecute(request) == true)
                {
                    KeyPaintCommand.Execute(request);
                }

                return;
            }
        }
    }

    private double UnitSize(KeyboardLayout layout)
    {
        var (width, height) = BoardSize(layout);
        return Math.Min(Bounds.Width / width, Bounds.Height / height);
    }

    private static (double Width, double Height) BoardSize(KeyboardLayout layout) =>
        (layout.Width + 2 * PlatePadding, layout.Height + 2 * PlatePadding);

    private static Rect KeyRectangle(LayoutKey key, double unit) => ToRectangle(key.X, key.Y, key.Width, 1, unit);

    private static Rect ToRectangle(double x, double y, double width, double height, double unit) => new(
        (PlatePadding + x + KeyGap / 2) * unit,
        (PlatePadding + y + KeyGap / 2) * unit,
        (width - KeyGap) * unit,
        (height - KeyGap) * unit);

    private static bool IsLight(RgbColor color) => 0.299 * color.Red + 0.587 * color.Green + 0.114 * color.Blue > 150;
}
