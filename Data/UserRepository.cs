using Microsoft.Data.Sqlite;
using DatingApp.Models;

namespace DatingApp.Data;

/// <summary>CRUD-операции над анкетами.</summary>
public sealed class UserRepository
{
    private readonly DatabaseService _database;

    public UserRepository(DatabaseService database)
    {
        _database = database;
    }

    public int Count()
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Users;";
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public User? GetByEmail(string email)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM Users WHERE Email = @email COLLATE NOCASE LIMIT 1;";
        command.Parameters.AddWithValue("@email", email.Trim());

        using var reader = command.ExecuteReader();
        return reader.Read() ? DataMapping.MapUser(reader) : null;
    }

    public User? GetById(int id)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT * FROM Users WHERE Id = @id LIMIT 1;";
        command.Parameters.AddWithValue("@id", id);

        using var reader = command.ExecuteReader();
        return reader.Read() ? DataMapping.MapUser(reader) : null;
    }

    public User Insert(User user)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO Users (Email, PasswordHash, Name, Age, Gender, City, Interests, Bio, LookingFor, PhotoPath)
            VALUES (@email, @passwordHash, @name, @age, @gender, @city, @interests, @bio, @lookingFor, @photoPath);
            SELECT last_insert_rowid();
            """;

        command.Parameters.AddWithValue("@email", user.Email.Trim());
        command.Parameters.AddWithValue("@passwordHash", user.PasswordHash);
        command.Parameters.AddWithValue("@name", user.Name.Trim());
        command.Parameters.AddWithValue("@age", user.Age);
        command.Parameters.AddWithValue("@gender", user.Gender);
        command.Parameters.AddWithValue("@city", user.City);
        command.Parameters.AddWithValue("@interests", user.Interests);
        command.Parameters.AddWithValue("@bio", user.Bio);
        command.Parameters.AddWithValue("@lookingFor", user.LookingFor);
        command.Parameters.AddWithValue("@photoPath", user.PhotoPath);

        user.Id = Convert.ToInt32(command.ExecuteScalar());
        return user;
    }

    public void Update(User user)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            UPDATE Users
            SET Email = @email,
                PasswordHash = @passwordHash,
                Name = @name,
                Age = @age,
                Gender = @gender,
                City = @city,
                Interests = @interests,
                Bio = @bio,
                LookingFor = @lookingFor,
                PhotoPath = @photoPath
            WHERE Id = @id;
            """;

        command.Parameters.AddWithValue("@email", user.Email.Trim());
        command.Parameters.AddWithValue("@passwordHash", user.PasswordHash);
        command.Parameters.AddWithValue("@name", user.Name.Trim());
        command.Parameters.AddWithValue("@age", user.Age);
        command.Parameters.AddWithValue("@gender", user.Gender);
        command.Parameters.AddWithValue("@city", user.City);
        command.Parameters.AddWithValue("@interests", user.Interests);
        command.Parameters.AddWithValue("@bio", user.Bio);
        command.Parameters.AddWithValue("@lookingFor", user.LookingFor);
        command.Parameters.AddWithValue("@photoPath", user.PhotoPath);
        command.Parameters.AddWithValue("@id", user.Id);

        command.ExecuteNonQuery();
    }

    public bool EmailExists(string email, int exceptUserId)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT EXISTS(SELECT 1 FROM Users WHERE Email = @email COLLATE NOCASE AND Id <> @id);";
        command.Parameters.AddWithValue("@email", email.Trim());
        command.Parameters.AddWithValue("@id", exceptUserId);

        return Convert.ToInt32(command.ExecuteScalar()) == 1;
    }

    /// <summary>Анкеты, которые ещё не оценивались текущим пользователем.</summary>
    public IReadOnlyList<User> GetCandidates(int currentUserId, string? city, int minAge, int maxAge)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT *
            FROM Users
            WHERE Id <> @currentUserId
              AND Age BETWEEN @minAge AND @maxAge
              AND (@city IS NULL OR City = @city COLLATE NOCASE)
              AND Id NOT IN (SELECT ToUserId FROM Likes WHERE FromUserId = @currentUserId)
            ORDER BY RANDOM();
            """;

        command.Parameters.AddWithValue("@currentUserId", currentUserId);
        command.Parameters.AddWithValue("@minAge", minAge);
        command.Parameters.AddWithValue("@maxAge", maxAge);
        command.Parameters.AddWithValue("@city", string.IsNullOrWhiteSpace(city) ? DBNull.Value : city);

        var users = new List<User>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            users.Add(DataMapping.MapUser(reader));
        }

        return users;
    }

    public IReadOnlyList<string> GetCities()
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT DISTINCT City FROM Users WHERE City <> '' ORDER BY City COLLATE NOCASE;";

        var cities = new List<string>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            cities.Add(reader.GetString(0));
        }

        return cities;
    }
}
