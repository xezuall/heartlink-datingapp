using DatingApp.Data;
using DatingApp.Models;

namespace DatingApp.Services;

public sealed record MatchResult(bool IsMatch, User? MatchedUser, int Compatibility);

/// <summary>
/// Поиск анкет, расчёт совместимости и логика взаимных лайков.
/// </summary>
public sealed class MatchService
{
    private readonly UserRepository _users;
    private readonly LikeRepository _likes;

    public MatchService(UserRepository users, LikeRepository likes)
    {
        _users = users;
        _likes = likes;
    }

    public IReadOnlyList<User> GetCandidates(User currentUser, string? city, int minAge, int maxAge) =>
        _users.GetCandidates(currentUser.Id, city, minAge, maxAge);

    public IReadOnlyList<string> GetCities() => _users.GetCities();

    public void Pass(User currentUser, User candidate) =>
        _likes.Save(currentUser.Id, candidate.Id, false);

    public MatchResult Like(User currentUser, User candidate)
    {
        _likes.Save(currentUser.Id, candidate.Id, true);

        var alreadyLikedMe = _likes.HasPositiveLike(candidate.Id, currentUser.Id);
        var isMatch = alreadyLikedMe || Random.Shared.NextDouble() < 0.75;

        if (isMatch)
        {
            _likes.Save(candidate.Id, currentUser.Id, true);
        }

        return new MatchResult(isMatch, isMatch ? candidate : null, CalculateCompatibility(currentUser, candidate));
    }

    public static int CalculateCompatibility(User first, User second)
    {
        var firstInterests = first.InterestsList
            .Select(item => item.ToLowerInvariant())
            .ToHashSet();
        var secondInterests = second.InterestsList
            .Select(item => item.ToLowerInvariant())
            .ToHashSet();

        if (firstInterests.Count == 0 || secondInterests.Count == 0)
        {
            return 40;
        }

        var common = firstInterests.Intersect(secondInterests).Count();
        var comparable = Math.Max(1, Math.Min(firstInterests.Count, secondInterests.Count));
        var percent = 40 + (int)Math.Round(60.0 * common / comparable);

        return Math.Clamp(percent, 0, 100);
    }

    public static IReadOnlyList<string> GetSharedInterests(User first, User second)
    {
        var secondInterests = new HashSet<string>(second.InterestsList, StringComparer.OrdinalIgnoreCase);

        return first.InterestsList
            .Where(secondInterests.Contains)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }
}
