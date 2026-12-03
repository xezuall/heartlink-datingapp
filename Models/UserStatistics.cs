namespace DatingApp.Models;

/// <summary>Сводная статистика пользователя для вкладки «Симпатии и статистика».</summary>
public sealed record UserStatistics(
    int LikesGiven,
    int MutualMatches,
    int MessagesCount,
    int SkippedCount);
