using DatingApp.Models;

namespace DatingApp.Data;

/// <summary>История переписки.</summary>
public sealed class MessageRepository
{
    private readonly DatabaseService _database;

    public MessageRepository(DatabaseService database)
    {
        _database = database;
    }

    public Message Insert(Message message)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            INSERT INTO Messages (SenderId, ReceiverId, Text, SentAt)
            VALUES (@senderId, @receiverId, @text, @sentAt);
            SELECT last_insert_rowid();
            """;

        command.Parameters.AddWithValue("@senderId", message.SenderId);
        command.Parameters.AddWithValue("@receiverId", message.ReceiverId);
        command.Parameters.AddWithValue("@text", message.Text);
        command.Parameters.AddWithValue("@sentAt", DataMapping.ToDb(message.SentAt));

        message.Id = Convert.ToInt32(command.ExecuteScalar());
        return message;
    }

    public IReadOnlyList<Message> GetConversation(int firstUserId, int secondUserId)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT *
            FROM Messages
            WHERE (SenderId = @firstUserId AND ReceiverId = @secondUserId)
               OR (SenderId = @secondUserId AND ReceiverId = @firstUserId)
            ORDER BY SentAt ASC, Id ASC;
            """;

        command.Parameters.AddWithValue("@firstUserId", firstUserId);
        command.Parameters.AddWithValue("@secondUserId", secondUserId);

        var messages = new List<Message>();
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            messages.Add(DataMapping.MapMessage(reader));
        }

        return messages;
    }

    /// <summary>Количество сообщений во всех диалогах пользователя (отправленные и полученные).</summary>
    public int CountForUser(int userId)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT COUNT(*) FROM Messages WHERE SenderId = @userId OR ReceiverId = @userId;";
        command.Parameters.AddWithValue("@userId", userId);
        return Convert.ToInt32(command.ExecuteScalar());
    }

    public Message? GetLastMessage(int firstUserId, int secondUserId)
    {
        using var connection = _database.OpenConnection();
        using var command = connection.CreateCommand();
        command.CommandText =
            """
            SELECT *
            FROM Messages
            WHERE (SenderId = @firstUserId AND ReceiverId = @secondUserId)
               OR (SenderId = @secondUserId AND ReceiverId = @firstUserId)
            ORDER BY SentAt DESC, Id DESC
            LIMIT 1;
            """;

        command.Parameters.AddWithValue("@firstUserId", firstUserId);
        command.Parameters.AddWithValue("@secondUserId", secondUserId);

        using var reader = command.ExecuteReader();
        return reader.Read() ? DataMapping.MapMessage(reader) : null;
    }
}
