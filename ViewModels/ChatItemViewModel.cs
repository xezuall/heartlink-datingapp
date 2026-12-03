using DatingApp.Helpers;
using DatingApp.Models;

namespace DatingApp.ViewModels;

/// <summary>Элемент списка чатов.</summary>
public sealed class ChatItemViewModel : ObservableObject
{
    private string _lastMessageText = "Начните общение 💬";
    private string _lastMessageTime = string.Empty;

    public ChatItemViewModel(User user, Message? lastMessage, int currentUserId)
    {
        User = user;
        ApplyLastMessage(lastMessage, currentUserId);
    }

    public User User { get; }

    public string LastMessageText
    {
        get => _lastMessageText;
        private set => SetProperty(ref _lastMessageText, value);
    }

    public string LastMessageTime
    {
        get => _lastMessageTime;
        private set => SetProperty(ref _lastMessageTime, value);
    }

    public void ApplyLastMessage(Message? message, int currentUserId)
    {
        if (message is null)
        {
            LastMessageText = "Начните общение 💬";
            LastMessageTime = string.Empty;
            return;
        }

        LastMessageText = (message.SenderId == currentUserId ? "Вы: " : string.Empty) + message.Text;
        LastMessageTime = TimeFormatter.ToChatTime(message.SentAt);
    }

    public override string ToString() => User.Name;
}

/// <summary>Сообщение, подготовленное для отображения пузырём.</summary>
public sealed class MessageViewModel
{
    public MessageViewModel(Message message, bool isMine)
    {
        Id = message.Id;
        Text = message.Text;
        SentAt = message.SentAt;
        IsMine = isMine;
    }

    public int Id { get; }
    public string Text { get; }
    public DateTime SentAt { get; }
    public bool IsMine { get; }
    public string TimeText => TimeFormatter.ToMessageTime(SentAt);

    public override string ToString() => Text;
}
