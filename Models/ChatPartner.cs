namespace DatingApp.Models;

/// <summary>
/// Пара для списка чатов: собеседник и последнее сообщение.
/// </summary>
public sealed class ChatPartner
{
    public required User User { get; init; }

    public Message? LastMessage { get; init; }
}
