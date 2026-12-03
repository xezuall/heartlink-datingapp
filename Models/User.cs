namespace DatingApp.Models;

/// <summary>
/// Анкета пользователя. Хранится в таблице Users.
/// </summary>
public sealed class User
{
    public int Id { get; set; }

    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public int Age { get; set; }

    public string Gender { get; set; } = string.Empty;

    public string City { get; set; } = string.Empty;

    public string Interests { get; set; } = string.Empty;

    public string Bio { get; set; } = string.Empty;

    /// <summary>Цель знакомства: серьёзные отношения, дружба или общение.</summary>
    public string LookingFor { get; set; } = "Серьёзные отношения";

    /// <summary>Путь к фото. Может быть относительным (Avatars/...) или абсолютным.</summary>
    public string PhotoPath { get; set; } = string.Empty;

    public IReadOnlyList<string> InterestsList =>
        (Interests ?? string.Empty)
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

    public string Initials
    {
        get
        {
            var parts = (Name ?? string.Empty)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            if (parts.Length == 0)
            {
                return "?";
            }

            if (parts.Length == 1)
            {
                return parts[0].Length >= 2
                    ? parts[0][..2].ToUpperInvariant()
                    : parts[0].ToUpperInvariant();
            }

            return string.Concat(parts[0][0], parts[1][0]).ToUpperInvariant();
        }
    }

    public override string ToString() => $"{Name}, {Age} ({City})";
}
