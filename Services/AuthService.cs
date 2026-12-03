using System.Net.Mail;
using System.IO;
using DatingApp.Data;
using DatingApp.Helpers;
using DatingApp.Models;

namespace DatingApp.Services;

public sealed record AuthResult(bool Success, string Error, User? User)
{
    public static AuthResult Ok(User user) => new(true, string.Empty, user);

    public static AuthResult Fail(string error) => new(false, error, null);
}

/// <summary>
/// Авторизация, регистрация и вход в демо-аккаунт.
/// </summary>
public sealed class AuthService
{
    public const string DemoEmail = "demo@heartlink.app";
    public const string DemoPassword = "demo123";

    private readonly UserRepository _users;
    private readonly LikeRepository _likes;
    private readonly MessageRepository _messages;
    private readonly AvatarService _avatars;

    public AuthService(
        UserRepository users,
        LikeRepository likes,
        MessageRepository messages,
        AvatarService avatars)
    {
        _users = users;
        _likes = likes;
        _messages = messages;
        _avatars = avatars;
    }

    public User? CurrentUser { get; private set; }

    public AuthResult Login(string email, string password)
    {
        email = (email ?? string.Empty).Trim();
        password ??= string.Empty;

        if (email.Length == 0 || password.Length == 0)
        {
            return AuthResult.Fail("Введите email и пароль.");
        }

        var user = _users.GetByEmail(email);
        if (user is null || !PasswordHasher.Verify(password, user.PasswordHash))
        {
            return AuthResult.Fail("Неверный email или пароль. Попробуйте ещё раз.");
        }

        CurrentUser = user;
        return AuthResult.Ok(user);
    }

    public AuthResult Register(
        string name,
        string email,
        string password,
        int age,
        string gender,
        string city,
        string interests,
        string bio,
        string lookingFor)
    {
        name = (name ?? string.Empty).Trim();
        email = (email ?? string.Empty).Trim().ToLowerInvariant();
        gender = (gender ?? string.Empty).Trim();
        city = (city ?? string.Empty).Trim();

        if (name.Length < 2)
        {
            return AuthResult.Fail("Укажите имя (минимум 2 символа).");
        }

        if (!MailAddress.TryCreate(email, out _))
        {
            return AuthResult.Fail("Введите корректный email.");
        }

        if ((password ?? string.Empty).Length < 6)
        {
            return AuthResult.Fail("Пароль должен содержать минимум 6 символов.");
        }

        if (age is < 18 or > 99)
        {
            return AuthResult.Fail("Возраст должен быть от 18 до 99 лет.");
        }

        if (gender.Length == 0 || city.Length == 0)
        {
            return AuthResult.Fail("Выберите пол и укажите город.");
        }

        if (_users.EmailExists(email, 0))
        {
            return AuthResult.Fail("Пользователь с таким email уже зарегистрирован.");
        }

        try
        {
            var user = new User
            {
                Email = email,
                PasswordHash = PasswordHasher.Hash(password!),
                Name = name,
                Age = age,
                Gender = gender,
                City = city,
                Interests = (interests ?? string.Empty).Trim(),
                Bio = (bio ?? string.Empty).Trim(),
                LookingFor = NormalizeLookingFor(lookingFor),
            };

            _users.Insert(user);
            user.PhotoPath = _avatars.CreateAvatar(user);
            _users.Update(user);

            CurrentUser = user;
            return AuthResult.Ok(user);
        }
        catch (Exception ex)
        {
            return AuthResult.Fail($"Не удалось создать аккаунт: {ex.Message}");
        }
    }

    /// <summary>Мгновенный вход под готовой демо-анкетой (создаётся при первом использовании).</summary>
    public AuthResult DemoLogin()
    {
        try
        {
            var user = _users.GetByEmail(DemoEmail);
            if (user is null)
            {
                user = new User
                {
                    Email = DemoEmail,
                    PasswordHash = PasswordHasher.Hash(DemoPassword),
                    Name = "Алекс",
                    Age = 24,
                    Gender = "Мужчина",
                    City = "Москва",
                    Interests = "Музыка, Кино, Спорт, Путешествия",
                    Bio =
                        "Люблю спонтанные поездки, хорошие плейлисты и утренний кофе. " +
                        "Ищу человека, с которым интересно и легко — от первого сообщения до совместных планов.",
                    LookingFor = "Серьёзные отношения",
                };

                _users.Insert(user);
            }

            if (!AvatarFileExists(user))
            {
                user.PhotoPath = _avatars.CreateAvatar(user);
                _users.Update(user);
            }

            SeedDemoChats(user);
            CurrentUser = user;
            return AuthResult.Ok(user);
        }
        catch (Exception ex)
        {
            return AuthResult.Fail($"Не удалось выполнить демо-вход: {ex.Message}");
        }
    }

    public void Logout() => CurrentUser = null;

    /// <summary>Добавляет демо-пользователю пару взаимных симпатий и живую переписку.</summary>
    private void SeedDemoChats(User demo)
    {
        var anna = _users.GetByEmail("anna@heartlink.app");
        var sofia = _users.GetByEmail("sofia@heartlink.app");

        if (anna is null || sofia is null)
        {
            return;
        }

        _likes.Save(demo.Id, anna.Id, true);
        _likes.Save(anna.Id, demo.Id, true);
        _likes.Save(demo.Id, sofia.Id, true);
        _likes.Save(sofia.Id, demo.Id, true);

        if (_messages.GetLastMessage(demo.Id, anna.Id) is null)
        {
            AddMessage(anna.Id, demo.Id, "Привет! Вижу, мы оба любим путешествия и кофе ✈️☕", DateTime.UtcNow.AddHours(-2));
            AddMessage(demo.Id, anna.Id, "Привет! Да, это моя любимая комбинация. Где была в последний раз?", DateTime.UtcNow.AddHours(-1.8));
            AddMessage(anna.Id, demo.Id, "В Тбилиси — влюбилась в город. А ты куда мечтаешь поехать?", DateTime.UtcNow.AddMinutes(-50));
        }

        if (_messages.GetLastMessage(demo.Id, sofia.Id) is null)
        {
            AddMessage(sofia.Id, demo.Id, "Привет 😊 Как проходит твой день?", DateTime.UtcNow.AddHours(-4));
            AddMessage(demo.Id, sofia.Id, "Привет! Отлично, только вернулся с прогулки. А у тебя как?", DateTime.UtcNow.AddHours(-3.8));
            AddMessage(sofia.Id, demo.Id, "Тоже хорошо: книга, плед и дождь за окном. Идеальный вечер 📖", DateTime.UtcNow.AddHours(-3.5));
        }
    }

    private void AddMessage(int senderId, int receiverId, string text, DateTime sentAt)
    {
        _messages.Insert(new Message
        {
            SenderId = senderId,
            ReceiverId = receiverId,
            Text = text,
            SentAt = sentAt,
        });
    }

    private static string NormalizeLookingFor(string value) =>
        string.IsNullOrWhiteSpace(value) ? "Серьёзные отношения" : value.Trim();

    private static bool AvatarFileExists(User user)
    {
        if (string.IsNullOrWhiteSpace(user.PhotoPath))
        {
            return false;
        }

        var path = Path.IsPathRooted(user.PhotoPath)
            ? user.PhotoPath
            : Path.Combine(AppContext.BaseDirectory, user.PhotoPath.Replace('/', Path.DirectorySeparatorChar));

        return File.Exists(path);
    }
}
