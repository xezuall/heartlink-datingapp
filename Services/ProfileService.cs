using System.IO;
using System.Windows;
using DatingApp.Data;
using DatingApp.Models;

namespace DatingApp.Services;

/// <summary>Сохранение анкеты и загрузка фотографии с компьютера.</summary>
public sealed class ProfileService
{
    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase) { ".jpg", ".jpeg", ".png", ".bmp" };

    private readonly DatabaseService _database;
    private readonly UserRepository _users;

    public ProfileService(DatabaseService database, UserRepository users)
    {
        _database = database;
        _users = users;
    }

    public bool IsEmailTaken(string email, int userId) => _users.EmailExists(email, userId);

    public void Save(User user) => _users.Update(user);

    /// <summary>Копирует выбранное фото в папку Avatars и обновляет анкету.</summary>
    public void SavePhoto(User user, string sourcePath)
    {
        var extension = Path.GetExtension(sourcePath);
        if (!AllowedExtensions.Contains(extension))
        {
            throw new InvalidOperationException("Поддерживаются изображения JPG, PNG и BMP.");
        }

        var newFileName = $"profile_{user.Id}_{DateTime.Now:yyyyMMddHHmmss}{extension.ToLowerInvariant()}";
        var destination = Path.Combine(_database.AvatarsDirectory, newFileName);
        File.Copy(sourcePath, destination, overwrite: true);

        var oldPhoto = ResolvePath(user.PhotoPath);
        user.PhotoPath = $"Avatars/{newFileName}";
        _users.Update(user);

        if (!string.IsNullOrWhiteSpace(oldPhoto)
            && File.Exists(oldPhoto)
            && oldPhoto.StartsWith(_database.AvatarsDirectory, StringComparison.OrdinalIgnoreCase)
            && !string.Equals(oldPhoto, destination, StringComparison.OrdinalIgnoreCase))
        {
            try
            {
                File.Delete(oldPhoto);
            }
            catch (IOException)
            {
                // Не критично: старый файл можно удалить позже.
            }
        }
    }

    private static string? ResolvePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return null;
        }

        return Path.IsPathRooted(path)
            ? path
            : Path.Combine(AppContext.BaseDirectory, path.Replace('/', Path.DirectorySeparatorChar));
    }
}

/// <summary>Абстракция над диалогом выбора файла (удобно тестировать и подменять).</summary>
public interface IFileDialogService
{
    string? PickImage();
}

public sealed class FileDialogService : IFileDialogService
{
    public string? PickImage()
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = "Выберите вашу фотографию",
            Filter = "Изображения|*.jpg;*.jpeg;*.png;*.bmp",
            CheckFileExists = true,
            Multiselect = false,
        };

        var owner = Application.Current?.MainWindow;
        var result = owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);

        return result == true ? dialog.FileName : null;
    }
}
