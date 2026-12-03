using DatingApp.Helpers;
using DatingApp.Models;
using DatingApp.Services;

namespace DatingApp.Data;

/// <summary>
/// Первичное наполнение базы: 8 реалистичных анкет и сгенерированные аватарки.
/// </summary>
public sealed class DatabaseInitializer
{
    private readonly DatabaseService _database;
    private readonly UserRepository _users;
    private readonly AvatarService _avatars;

    public DatabaseInitializer(DatabaseService database, UserRepository users, AvatarService avatars)
    {
        _database = database;
        _users = users;
        _avatars = avatars;
    }

    public void Initialize()
    {
        _database.EnsureSchema();

        if (_users.Count() > 0)
        {
            return;
        }

        // Один хеш на всех тестовых пользователей: пароль demo123.
        var demoPasswordHash = PasswordHasher.Hash("demo123");

        foreach (var profile in SeedProfiles)
        {
            var user = new User
            {
                Email = profile.Email,
                PasswordHash = demoPasswordHash,
                Name = profile.Name,
                Age = profile.Age,
                Gender = profile.Gender,
                City = profile.City,
                Interests = profile.Interests,
                Bio = profile.Bio,
                LookingFor = profile.LookingFor,
                PhotoPath = string.Empty,
            };

            _users.Insert(user);
            user.PhotoPath = _avatars.CreateAvatar(user);
            _users.Update(user);
        }
    }

    /// <summary>Тестовые анкеты: разные имена, города, интересы и истории.</summary>
    public static IReadOnlyList<SeedProfile> SeedProfiles { get; } =
    [
        new(
            "Анна",
            24,
            "Женщина",
            "Москва",
            "Фотография, Путешествия, Кофе, Искусство",
            "Ищу человека, с которым можно смеяться над глупостями и молчать вдвоём. Люблю плёночные фотоаппараты, утренний кофе и спонтанные поездки на выходные.",
            "Серьёзные отношения",
            "anna@heartlink.app"),
        new(
            "София",
            22,
            "Женщина",
            "Санкт-Петербург",
            "Музыка, Книги, Йога, Вино",
            "Живу между книгами и концертами. Верю, что лучшие вечера начинаются с хорошей музыки и заканчиваются разговорами до утра.",
            "Общение",
            "sofia@heartlink.app"),
        new(
            "Мария",
            26,
            "Женщина",
            "Казань",
            "Кулинария, Танцы, Кино, Собаки",
            "Готовлю лучшую пасту в городе и танцую сальсу хуже, чем хочу. Ищу того, кто разделит со мной ужин и воскресные прогулки с собакой.",
            "Серьёзные отношения",
            "maria@heartlink.app"),
        new(
            "Екатерина",
            28,
            "Женщина",
            "Екатеринбург",
            "Спорт, Путешествия, Горные лыжи, Фотография",
            "Маркетолог днём, искательница приключений вечером. Люблю горы, длинные маршруты и людей, которые не боятся пробовать новое.",
            "Серьёзные отношения",
            "ekaterina@heartlink.app"),
        new(
            "Дмитрий",
            25,
            "Мужчина",
            "Москва",
            "Программирование, Настольные игры, Гитара, Спорт",
            "Пишу код, играю на гитаре и собираю друзей на настолки по пятницам. Ценю юмор, честность и умение вовремя выключить ноутбук.",
            "Дружба",
            "dmitry@heartlink.app"),
        new(
            "Артём",
            27,
            "Мужчина",
            "Новосибирск",
            "Велосипед, Кино, Путешествия, Кофе",
            "Велосипед, кофе и хорошее кино — моя формула выходных. Люблю дорогу, новые города и разговоры о фильмах, которые цепляют.",
            "Общение",
            "artem@heartlink.app"),
        new(
            "Илья",
            21,
            "Мужчина",
            "Санкт-Петербург",
            "Музыка, Искусство, Книги, Театр",
            "Студент-культуролог, завсегдатай маленьких театров и виниловых магазинов. Ищу вдохновляющего человека для долгих прогулок по набережным.",
            "Дружба",
            "ilya@heartlink.app"),
        new(
            "Никита",
            23,
            "Мужчина",
            "Казань",
            "Спорт, Кулинария, Автомобили, Кино",
            "Тренируюсь, готовлю и иногда катаюсь по городу без цели. Легко на подъём, люблю пробовать новые места и не люблю пустые обещания.",
            "Серьёзные отношения",
            "nikita@heartlink.app"),
    ];
}

public sealed record SeedProfile(
    string Name,
    int Age,
    string Gender,
    string City,
    string Interests,
    string Bio,
    string LookingFor,
    string Email);
