using Microsoft.Data.Sqlite;
using System.IO;

namespace DatingApp.Data;

/// <summary>
/// Отвечает за расположение файла базы данных, подключение и создание схемы.
/// dating.db и папка Avatars лежат рядом с исполняемым файлом.
/// </summary>
public sealed class DatabaseService
{
    public DatabaseService()
    {
        BaseDirectory = AppContext.BaseDirectory;
        DatabasePath = Path.Combine(BaseDirectory, "dating.db");
        AvatarsDirectory = Path.Combine(BaseDirectory, "Avatars");
        ConnectionString = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            ForeignKeys = true,
            Pooling = true,
        }.ToString();

        Directory.CreateDirectory(AvatarsDirectory);
    }

    public string BaseDirectory { get; }

    public string DatabasePath { get; }

    public string AvatarsDirectory { get; }

    public string ConnectionString { get; }

    public SqliteConnection OpenConnection()
    {
        var connection = new SqliteConnection(ConnectionString);
        connection.Open();

        using var pragma = connection.CreateCommand();
        pragma.CommandText = "PRAGMA foreign_keys = ON; PRAGMA busy_timeout = 5000;";
        pragma.ExecuteNonQuery();

        return connection;
    }

    /// <summary>Создаёт таблицы и индексы, если их ещё нет.</summary>
    public void EnsureSchema()
    {
        using var connection = OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            PRAGMA journal_mode = WAL;

            CREATE TABLE IF NOT EXISTS Users
            (
                Id           INTEGER PRIMARY KEY,
                Email        TEXT NOT NULL UNIQUE,
                PasswordHash TEXT NOT NULL,
                Name         TEXT NOT NULL,
                Age          INTEGER NOT NULL,
                Gender       TEXT NOT NULL,
                City         TEXT NOT NULL,
                Interests    TEXT NOT NULL DEFAULT '',
                Bio          TEXT NOT NULL DEFAULT '',
                LookingFor   TEXT NOT NULL DEFAULT 'Серьёзные отношения',
                PhotoPath    TEXT NOT NULL DEFAULT ''
            );

            CREATE TABLE IF NOT EXISTS Likes
            (
                Id         INTEGER PRIMARY KEY,
                FromUserId INTEGER NOT NULL,
                ToUserId   INTEGER NOT NULL,
                IsLike     INTEGER NOT NULL DEFAULT 1,
                CreatedAt  TEXT NOT NULL,
                FOREIGN KEY (FromUserId) REFERENCES Users (Id) ON DELETE CASCADE,
                FOREIGN KEY (ToUserId)   REFERENCES Users (Id) ON DELETE CASCADE,
                UNIQUE (FromUserId, ToUserId)
            );

            CREATE TABLE IF NOT EXISTS Messages
            (
                Id         INTEGER PRIMARY KEY,
                SenderId   INTEGER NOT NULL,
                ReceiverId INTEGER NOT NULL,
                Text       TEXT NOT NULL,
                SentAt     TEXT NOT NULL,
                FOREIGN KEY (SenderId)   REFERENCES Users (Id) ON DELETE CASCADE,
                FOREIGN KEY (ReceiverId) REFERENCES Users (Id) ON DELETE CASCADE
            );

            CREATE INDEX IF NOT EXISTS IX_Likes_ToUser ON Likes (ToUserId, IsLike);
            CREATE INDEX IF NOT EXISTS IX_Messages_Participants ON Messages (SenderId, ReceiverId, SentAt);
            CREATE INDEX IF NOT EXISTS IX_Users_CityAge ON Users (City, Age);
            """;

        command.ExecuteNonQuery();

        EnsureLookingForColumn(connection);
    }

    /// <summary>Добавляет колонку LookingFor в базы, созданные предыдущей версией приложения.</summary>
    private static void EnsureLookingForColumn(SqliteConnection connection)
    {
        var exists = false;

        using (var check = connection.CreateCommand())
        {
            check.CommandText = "PRAGMA table_info(Users);";

            using var reader = check.ExecuteReader();
            while (reader.Read())
            {
                if (string.Equals(reader.GetString(1), "LookingFor", StringComparison.OrdinalIgnoreCase))
                {
                    exists = true;
                    break;
                }
            }
        }

        if (exists)
        {
            return;
        }

        using var alter = connection.CreateCommand();
        alter.CommandText = "ALTER TABLE Users ADD COLUMN LookingFor TEXT NOT NULL DEFAULT 'Серьёзные отношения';";
        alter.ExecuteNonQuery();
    }
}
