using DatingApp.Data;
using DatingApp.Models;

namespace DatingApp.Services;

/// <summary>
/// Чаты: список взаимных симпатий, переписка и живые автоответы.
/// </summary>
public sealed class ChatService
{
    private static readonly string[] NeutralReplies =
    [
        "Звучит очень здорово! Расскажи подробнее 😊",
        "Мне нравится ход твоих мыслей 😄",
        "О, это интересно! А что тебе нравится в этом больше всего?",
        "Сегодня отличный день для прогулки. Ты любишь гулять вечером?",
        "Кстати, об этом можно говорить часами. Может, обсудим за чашкой кофе?",
        "Ты сейчас на работе или уже отдыхаешь?",
    ];

    private static readonly string[] SharedInterestReplies =
    [
        "Кстати, я тоже люблю {0}! Это уже неплохое начало 😊",
        "Смотрю, наши вкусы совпадают: {0}. Обожаю такие совпадения ✨",
        "{0} — отличная тема! Могла бы обсуждать это очень долго.",
    ];

    private readonly LikeRepository _likes;
    private readonly MessageRepository _messages;

    public ChatService(LikeRepository likes, MessageRepository messages)
    {
        _likes = likes;
        _messages = messages;
    }

    public IReadOnlyList<ChatPartner> GetChats(int currentUserId)
    {
        var partners = _likes.GetMutualUsers(currentUserId);

        return partners
            .Select(user => new ChatPartner
            {
                User = user,
                LastMessage = _messages.GetLastMessage(currentUserId, user.Id),
            })
            .OrderByDescending(chat => chat.LastMessage?.SentAt ?? DateTime.MinValue)
            .ThenBy(chat => chat.User.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public IReadOnlyList<Message> GetConversation(int currentUserId, int partnerId) =>
        _messages.GetConversation(currentUserId, partnerId);

    public Message SendMessage(int senderId, int receiverId, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            throw new ArgumentException("Сообщение не может быть пустым.", nameof(text));
        }

        return _messages.Insert(new Message
        {
            SenderId = senderId,
            ReceiverId = receiverId,
            Text = text.Trim(),
            SentAt = DateTime.UtcNow,
        });
    }

    /// <summary>Формирует и сохраняет логичный автоответ собеседника.</summary>
    public Message CreateAutoReply(User currentUser, User partner, string incomingText)
    {
        var reply = BuildReply(currentUser, partner, incomingText);

        return _messages.Insert(new Message
        {
            SenderId = partner.Id,
            ReceiverId = currentUser.Id,
            Text = reply,
            SentAt = DateTime.UtcNow,
        });
    }

    private static string BuildReply(User currentUser, User partner, string incomingText)
    {
        var text = (incomingText ?? string.Empty).Trim().ToLowerInvariant();

        if (text.Contains("привет") || text.Contains("здравств") || text.Contains("хай"))
        {
            return "Привет! Очень приятно 😊 Как проходит твой день?";
        }

        if (text.Contains("как дела") || text.Contains("как ты") || text.Contains("как настроение"))
        {
            return "Всё отлично, спасибо! Немного устал(а) после насыщенного дня, но вечер обещает быть уютным. А у тебя как?";
        }

        if (text.Contains("встрет") || text.Contains("свидан") || text.Contains("кофе") || text.Contains("погуля"))
        {
            return "С удовольствием! Мне нравится идея. Давай выберем день и место — только не слишком пафосное, ладно? 😊";
        }

        if (text.Contains("люблю") || text.Contains("нравится"))
        {
            return "Видно, что ты увлечён(а) этим по-настоящему. Это подкупает! Расскажи, с чего всё началось?";
        }

        var shared = MatchService.GetSharedInterests(currentUser, partner);
        if (shared.Count > 0)
        {
            var phrase = SharedInterestReplies[Random.Shared.Next(SharedInterestReplies.Length)];
            return string.Format(phrase, shared[Random.Shared.Next(shared.Count)]);
        }

        if (text.Contains('?'))
        {
            return "Интересный вопрос! Дай подумать… Пожалуй, да, но с некоторыми оговорками 😄 А ты как считаешь?";
        }

        return NeutralReplies[Random.Shared.Next(NeutralReplies.Length)];
    }
}
