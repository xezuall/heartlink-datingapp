using DatingApp.Data;
using DatingApp.Models;

namespace DatingApp.Services;

/// <summary>
/// Прикладной сервис симпатий, истории просмотров и пользовательской статистики.
/// История хранится в той же таблице Likes, что и взаимные симпатии: 3 таблицы в SQLite.
/// </summary>
public sealed class ProfileHistoryService
{
    private readonly LikeRepository _likes;
    private readonly MessageRepository _messages;

    public ProfileHistoryService(LikeRepository likes, MessageRepository messages)
    {
        _likes = likes;
        _messages = messages;
    }

    /// <summary>Лайки и пропуски с данными анкет — для ленты «Симпатии и история».</summary>
    public IReadOnlyList<Like> GetHistory(int userId) => _likes.GetRatedProfiles(userId);

    /// <summary>Сбрасывает только пропуски: лайки, мэтчи и переписка остаются нетронутыми.</summary>
    public int Reset(int userId) => _likes.ClearPasses(userId);

    /// <summary>Удаляет пропуск, чтобы анкета снова появилась в поиске.</summary>
    public void ReturnToSearch(int userId, int targetUserId) => _likes.Remove(userId, targetUserId);

    public UserStatistics GetStatistics(int userId) => new(
        LikesGiven: _likes.CountGivenLikes(userId),
        MutualMatches: _likes.CountMutualMatches(userId),
        MessagesCount: _messages.CountForUser(userId),
        SkippedCount: _likes.CountSkipped(userId));
}
