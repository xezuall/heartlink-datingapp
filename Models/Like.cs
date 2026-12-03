namespace DatingApp.Models;

/// <summary>
/// Лайк или пропуск. IsLike = 1 — симпатия, 0 — пропуск.
/// </summary>
public sealed class Like
{
    public int Id { get; set; }

    public int FromUserId { get; set; }

    public int ToUserId { get; set; }

    public bool IsLike { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>Анкета, к которой относится оценка (заполняется при чтении истории).</summary>
    public User TargetUser { get; set; } = new();
}
