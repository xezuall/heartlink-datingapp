using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;

namespace DatingApp.Converters;

/// <summary>
/// Детерминированно окрашивает бейджи интересов в палитру приложения.
/// ConverterParameter: "border" — рамка, "text" — текст, иначе фон.
/// </summary>
public sealed class InterestToBrushConverter : IValueConverter
{
    private static readonly Color[] Palette =
    [
        Color.FromRgb(0xFF, 0x6B, 0x9D),
        Color.FromRgb(0xA7, 0x8B, 0xFA),
        Color.FromRgb(0x5E, 0xEA, 0xD4),
        Color.FromRgb(0xFF, 0xB8, 0x6B),
        Color.FromRgb(0x7D, 0xD3, 0xFC),
        Color.FromRgb(0xF0, 0x9F, 0xFF),
    ];

    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        var text = value as string ?? string.Empty;
        var hash = 17;
        foreach (var character in text)
        {
            hash = unchecked(hash * 31 + character);
        }

        var color = Palette[Math.Abs(hash) % Palette.Length];
        var mode = parameter as string ?? string.Empty;

        Color result = mode.ToLowerInvariant() switch
        {
            "border" => Color.FromArgb(0x80, color.R, color.G, color.B),
            "text" => Lighten(color, 0.35),
            _ => Color.FromArgb(0x30, color.R, color.G, color.B),
        };

        var brush = new SolidColorBrush(result);
        brush.Freeze();
        return brush;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture) =>
        throw new NotSupportedException();

    private static Color Lighten(Color color, double amount) => Color.FromRgb(
        (byte)Math.Min(255, color.R + (255 - color.R) * amount),
        (byte)Math.Min(255, color.G + (255 - color.G) * amount),
        (byte)Math.Min(255, color.B + (255 - color.B) * amount));
}
