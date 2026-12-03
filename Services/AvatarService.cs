using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace DatingApp.Services;

/// <summary>
/// Программно рисует цветные аватарки с инициалами и сохраняет их в Avatars рядом с exe.
/// Работает офлайн, без внешних картинок и интернета.
/// </summary>
public sealed class AvatarService
{
    private static readonly (Color From, Color To)[] Palettes =
    [
        (Color.FromRgb(0xFF, 0x4E, 0x8C), Color.FromRgb(0x8B, 0x5C, 0xF6)),
        (Color.FromRgb(0x2E, 0xC4, 0xB6), Color.FromRgb(0x1D, 0x6F, 0xF0)),
        (Color.FromRgb(0xFF, 0x9A, 0x3D), Color.FromRgb(0xF0, 0x4C, 0x6B)),
        (Color.FromRgb(0x7A, 0x5C, 0xFF), Color.FromRgb(0xE0, 0x5C, 0xD6)),
        (Color.FromRgb(0x3D, 0xDC, 0x97), Color.FromRgb(0x0E, 0x9F, 0x9B)),
        (Color.FromRgb(0xF4, 0x67, 0x59), Color.FromRgb(0xB4, 0x3A, 0xE8)),
        (Color.FromRgb(0x4F, 0xAC, 0xFE), Color.FromRgb(0x7B, 0x4D, 0xFF)),
        (Color.FromRgb(0xFF, 0x76, 0x59), Color.FromRgb(0xFF, 0xB1, 0x4D)),
    ];

    private readonly Data.DatabaseService _database;

    public AvatarService(Data.DatabaseService database)
    {
        _database = database;
    }

    /// <summary>Создаёт PNG-аватар для пользователя и возвращает относительный путь.</summary>
    public string CreateAvatar(Models.User user)
    {
        var fileName = $"user_{user.Id}.png";
        var fullPath = Path.Combine(_database.AvatarsDirectory, fileName);

        RenderAvatar(fullPath, user.Name, user.Id);

        return $"Avatars/{fileName}";
    }

    public void RenderAvatar(string fullPath, string name, int seed)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        const int size = 512;
        var palette = Palettes[Math.Abs(seed) % Palettes.Length];

        var visual = new DrawingVisual();
        using (var context = visual.RenderOpen())
        {
            var background = new LinearGradientBrush(palette.From, palette.To, new Point(0, 0), new Point(1, 1));
            context.DrawRectangle(background, null, new Rect(0, 0, size, size));

            // Декоративные круги, чтобы аватар выглядел «живым».
            context.DrawEllipse(new SolidColorBrush(Color.FromArgb(34, 255, 255, 255)), null, new Point(410, 92), 185, 185);
            context.DrawEllipse(new SolidColorBrush(Color.FromArgb(22, 255, 255, 255)), null, new Point(92, 438), 150, 150);
            context.DrawEllipse(new SolidColorBrush(Color.FromArgb(26, 0, 0, 0)), null, new Point(460, 470), 190, 190);

            var ringPen = new Pen(new SolidColorBrush(Color.FromArgb(90, 255, 255, 255)), 10);
            context.DrawEllipse(null, ringPen, new Point(256, 256), 196, 196);

            var initials = GetInitials(name);
            var typeface = new Typeface(
                new FontFamily("Segoe UI Variable Display, Segoe UI"),
                FontStyles.Normal,
                FontWeights.SemiBold,
                FontStretches.Normal);

            var text = new FormattedText(
                initials,
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                typeface,
                168,
                Brushes.White,
                1.0);

            var shadow = new FormattedText(
                initials,
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                typeface,
                168,
                new SolidColorBrush(Color.FromArgb(70, 0, 0, 0)),
                1.0);

            var point = new Point((size - text.Width) / 2, (size - text.Height) / 2);
            context.DrawText(shadow, new Point(point.X + 4, point.Y + 6));
            context.DrawText(text, point);
        }

        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        bitmap.Freeze();

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));

        using var stream = File.Create(fullPath);
        encoder.Save(stream);
    }

    private static string GetInitials(string name)
    {
        var parts = (name ?? string.Empty)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (parts.Length == 0)
        {
            return "?";
        }

        if (parts.Length == 1)
        {
            return parts[0].Length >= 2 ? parts[0][..2].ToUpperInvariant() : parts[0].ToUpperInvariant();
        }

        return string.Concat(parts[0][0], parts[1][0]).ToUpperInvariant();
    }
}
