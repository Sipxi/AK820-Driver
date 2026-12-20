using System.Globalization;
using Ak820Driver.Core.Lighting;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace Ak820Driver.App.Converters;

public sealed class RgbColorToBrushConverter : IValueConverter
{
    public static RgbColorToBrushConverter Instance { get; } = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        value is RgbColor color ? new SolidColorBrush(Color.FromRgb(color.Red, color.Green, color.Blue)) : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
