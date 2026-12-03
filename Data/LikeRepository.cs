using DatingApp.Models;

namespace DatingApp.Data;

/// <summary>Лайки, пропуски и взаимные симпатии.</summary>
public sealed class LikeRepository
{
    private readonly DatabaseService _database;

    public LikeRepository(DatabaseService database)
    {
        _database = database;
    }

    /// <summary>Сохраняет лайк/пропуск. Повторная оценка обновляет существующую запись.</summary>
    public void Save(int fromUserId, int toUserId, bool isLike)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO Likes (FromUserId, ToUserId, IsLike, CreatedAt)
            VALUES (@fromUserId, @toUserId, @isLike, @createdAt)
            ON CONFLICT (FromUserId, ToUserId)
            DO UPDATE SET IsLike = excluded.IsLike, CreatedAt = excluded.CreatedAt;
            """;

        command.Parameters.AddWithValue("@fromUserId", fromUserId);
        command.Parameters.AddWithValue("@toUserId", toUserId);
        command.Parameters.AddWithValue("@isLike", isLike ? 1 : 0);
        command.Parameters.AddWithValue("@createdAt", DataMapping.ToDb(DateTime.UtcNow));
        command.ExecuteNonQuery();
    }

    public bool HasPositiveLike(int fromUserId, int toUserId)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
            "SELECT EXISTS(SELECT 1 FROM Likes WHERE FromUserId = @fromUserId AND ToUserId = @toUserId AND IsLike = 1);";
        command.Parameters.AddWithValue("@fromUserId", fromUserId);
        command.Parameters.AddWithValue("@toUserId", toUserId);
        return Convert.ToInt32(command.ExecuteScalar()) == 1;
    }

    public bool IsMutual(int firstUserId, int secondUserId) =>
        HasPositiveLike(firstUserId, secondUserId) && HasPositiveLike(secondUserId, firstUserId);

    /// <summary>Удаляет оценку (нужно при возврате пропущенной анкеты в поиск).</summary>
    public void Remove(int fromUserId, int toUserId)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Likes WHERE FromUserId = @fromUserId AND ToUserId = @toUserId;";
        command.Parameters.AddWithValue("@fromUserId", fromUserId);
        command.Parameters.AddWithValue("@toUserId", toUserId);
        command.ExecuteNonQuery();
    }

    /// <summary>
    /// Сбрасывает историю пропусков: удаляет только IsLike = 0.
    /// Лайки, взаимные симпатии и переписка сохраняются.
    /// </summary>
    public int ClearPasses(int userId)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM Likes WHERE FromUserId = @userId AND IsLike = 0;";
        command.Parameters.AddWithValue("@userId", userId);
        return command.ExecuteNonQuery();
    }

    /// <summary>Оценённые анкеты вместе с данными профиля для ленты истории.</summary>
    public IReadOnlyList<Like> GetRatedProfiles(int userId)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT l.Id AS LikeId,
                   l.FromUserId,
                   l.ToUserId,
                   l.IsLike,
                   l.CreatedAt,
                   u.Id AS TargetId,
                   u.Email AS TargetEmail,
                   u.PasswordHash AS TargetPasswordHash,
                   u.Name AS TargetName,
                   u.Age AS TargetAge,
                   u.Gender AS TargetGender,
                   u.City AS TargetCity,
                   u.Interests AS TargetInterests,
                   u.Bio AS TargetBio,
                   u.LookingFor AS TargetLookingFor,
                   u.PhotoPath AS TargetPhotoPath
            FROM Likes l
            INNER JOIN Users u ON u.Id = l.ToUserId
            WHERE l.FromUserId = @userId
            ORDER BY l.CreatedAt DESC, l.Id DESC;
            """;

        command.Parameters.AddWithValue("@userId", userId);

        var rated = new List<Like>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            rated.Add(DataMapping.MapRatedLike(reader));
        }

        return rated;
    }

    /// <summary>Сколько анкет пользователь пропустил.</summary>
    public int CountSkipped(int userId)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Likes WHERE FromUserId = @userId AND IsLike = 0;";
        command.Parameters.AddWithValue("@userId", userId);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    /// <summary>Сколько положительных лайков поставил пользователь.</summary>
    public int CountGivenLikes(int userId)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Likes WHERE FromUserId = @userId AND IsLike = 1;";
        command.Parameters.AddWithValue("@userId", userId);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    /// <summary>Сколько взаимных симпатий у пользователя.</summary>
    public int CountMutualMatches(int userId)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT COUNT(*)
            FROM Likes outgoing
            INNER JOIN Likes incoming
                ON incoming.FromUserId = outgoing.ToUserId
               AND incoming.ToUserId = outgoing.FromUserId
               AND incoming.IsLike = 1
            WHERE outgoing.FromUserId = @userId
              AND outgoing.IsLike = 1;
            """;
        command.Parameters.AddWithValue("@userId", userId);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    /// <summary>Пользователи, с которыми у текущего пользователя взаимная симпатия.</summary>
    public IReadOnlyList<User> GetMutualUsers(int currentUserId)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT u.*
            FROM Users u
            INNER JOIN Likes outgoing
                ON outgoing.ToUserId = u.Id
               AND outgoing.FromUserId = @currentUserId
               AND outgoing.IsLike = 1
            INNER JOIN Likes incoming
                ON incoming.FromUserId = u.Id
               AND incoming.ToUserId = @currentUserId
               AND incoming.IsLike = 1
            WHERE u.Id <> @currentUserId
            ORDER BY u.Name COLLATE NOCASE;
            """;

        command.Parameters.AddWithValue("@currentUserId", currentUserId);

        var users = new List<User>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            users.Add(DataMapping.MapUser(reader));
        }

        return users;
    }
}
