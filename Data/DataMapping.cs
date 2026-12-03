using System.Globalization;
using Microsoft.Data.Sqlite;
using DatingApp.Models;

namespace DatingApp.Data;

/// <summary>Преобразование значений SQLite в модели приложения.</summary>
internal static class DataMapping
{
    public static string ToDb(DateTime value) =>
        value.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture);

    public static DateTime FromDb(string value) =>
        DateTime.Parse(value, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind);

    public static User MapUser(SqliteDataReader reader) => new()
    {
        Id = reader.GetInt32(reader.GetOrdinal("Id")),
        Email = reader.GetString(reader.GetOrdinal("Email")),
        PasswordHash = reader.GetString(reader.GetOrdinal("PasswordHash")),
        Name = reader.GetString(reader.GetOrdinal("Name")),
        Age = reader.GetInt32(reader.GetOrdinal("Age")),
        Gender = reader.GetString(reader.GetOrdinal("Gender")),
        City = reader.GetString(reader.GetOrdinal("City")),
        Interests = reader.GetString(reader.GetOrdinal("Interests")),
        Bio = reader.GetString(reader.GetOrdinal("Bio")),
        LookingFor = reader.GetString(reader.GetOrdinal("LookingFor")),
        PhotoPath = reader.GetString(reader.GetOrdinal("PhotoPath")),
    };

    /// <summary>Читает лайк/пропуск вместе с данными целевой анкеты.</summary>
    public static Like MapRatedLike(SqliteDataReader reader) => new()
    {
        Id = reader.GetInt32(reader.GetOrdinal("LikeId")),
        FromUserId = reader.GetInt32(reader.GetOrdinal("FromUserId")),
        ToUserId = reader.GetInt32(reader.GetOrdinal("ToUserId")),
        IsLike = reader.GetInt32(reader.GetOrdinal("IsLike")) == 1,
        CreatedAt = FromDb(reader.GetString(reader.GetOrdinal("CreatedAt"))),
        TargetUser = new User
        {
            Id = reader.GetInt32(reader.GetOrdinal("TargetId")),
            Email = reader.GetString(reader.GetOrdinal("TargetEmail")),
            PasswordHash = reader.GetString(reader.GetOrdinal("TargetPasswordHash")),
            Name = reader.GetString(reader.GetOrdinal("TargetName")),
            Age = reader.GetInt32(reader.GetOrdinal("TargetAge")),
            Gender = reader.GetString(reader.GetOrdinal("TargetGender")),
            City = reader.GetString(reader.GetOrdinal("TargetCity")),
            Interests = reader.GetString(reader.GetOrdinal("TargetInterests")),
            Bio = reader.GetString(reader.GetOrdinal("TargetBio")),
            LookingFor = reader.GetString(reader.GetOrdinal("TargetLookingFor")),
            PhotoPath = reader.GetString(reader.GetOrdinal("TargetPhotoPath")),
        },
    };

    public static Message MapMessage(SqliteDataReader reader) => new()
    {
        Id = reader.GetInt32(reader.GetOrdinal("Id")),
        SenderId = reader.GetInt32(reader.GetOrdinal("SenderId")),
        ReceiverId = reader.GetInt32(reader.GetOrdinal("ReceiverId")),
        Text = reader.GetString(reader.GetOrdinal("Text")),
        SentAt = FromDb(reader.GetString(reader.GetOrdinal("SentAt"))),
    };
}
