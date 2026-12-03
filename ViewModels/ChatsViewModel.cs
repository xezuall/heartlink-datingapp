using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using DatingApp.Models;
using DatingApp.Services;

namespace DatingApp.ViewModels;

/// <summary>Список взаимных симпатий и окно переписки с автоответами.</summary>
public sealed class ChatsViewModel : ObservableObject
{
    private readonly ChatService _chatService;
    private readonly User _currentUser;

    private ChatItemViewModel? _selectedChat;
    private string _newMessageText = string.Empty;
    private bool _isTyping;

    public ChatsViewModel(ChatService chatService, User currentUser)
    {
        _chatService = chatService;
        _currentUser = currentUser;

        Chats = [];
        Messages = [];
        Chats.CollectionChanged += (_, _) => OnPropertyChanged(nameof(HasChats));

        SendCommand = new RelayCommand(Send, CanSend);

        Reload();
    }

    public ObservableCollection<ChatItemViewModel> Chats { get; }

    public ObservableCollection<MessageViewModel> Messages { get; }

    public ChatItemViewModel? SelectedChat
    {
        get => _selectedChat;
        set
        {
            if (SetProperty(ref _selectedChat, value))
            {
                OnPropertyChanged(nameof(HasSelectedChat));
                OnPropertyChanged(nameof(SelectedChatSubtitle));
                IsTyping = false;
                LoadConversation();
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public bool HasSelectedChat => SelectedChat is not null;
    public bool HasChats => Chats.Count > 0;

    public string SelectedChatSubtitle =>
        SelectedChat is null ? string.Empty : $"{SelectedChat.User.Age} лет · {SelectedChat.User.City}";

    public string NewMessageText
    {
        get => _newMessageText;
        set
        {
            if (SetProperty(ref _newMessageText, value))
            {
                CommandManager.InvalidateRequerySuggested();
            }
        }
    }

    public bool IsTyping
    {
        get => _isTyping;
        private set => SetProperty(ref _isTyping, value);
    }

    public ICommand SendCommand { get; }

    /// <summary>Перечитывает взаимные симпатии (например, после нового матча).</summary>
    public void Reload()
    {
        var selectedId = SelectedChat?.User.Id;

        var chats = _chatService.GetChats(_currentUser.Id);
        Chats.Clear();

        foreach (var partner in chats)
        {
            Chats.Add(new ChatItemViewModel(partner.User, partner.LastMessage, _currentUser.Id));
        }

        SelectedChat = selectedId is not null
            ? Chats.FirstOrDefault(chat => chat.User.Id == selectedId) ?? Chats.FirstOrDefault()
            : Chats.FirstOrDefault();
    }

    private void LoadConversation()
    {
        Messages.Clear();

        if (SelectedChat is null)
        {
            return;
        }

        foreach (var message in _chatService.GetConversation(_currentUser.Id, SelectedChat.User.Id))
        {
            Messages.Add(new MessageViewModel(message, message.SenderId == _currentUser.Id));
        }
    }

    private bool CanSend() =>
        SelectedChat is not null && !string.IsNullOrWhiteSpace(NewMessageText);

    private void Send()
    {
        var chat = SelectedChat;
        var text = NewMessageText.Trim();

        if (chat is null || text.Length == 0)
        {
            return;
        }

        try
        {
            var message = _chatService.SendMessage(_currentUser.Id, chat.User.Id, text);

            Messages.Add(new MessageViewModel(message, true));
            chat.ApplyLastMessage(message, _currentUser.Id);
            NewMessageText = string.Empty;
            IsTyping = true;

            _ = SimulateReplyAsync(chat, text);
        }
        catch (Exception ex)
        {
            NewMessageText = text;
            MessageBox.Show(
                $"Не удалось отправить сообщение: {ex.Message}",
                "Ошибка",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
    }

    private async Task SimulateReplyAsync(ChatItemViewModel chat, string sentText)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(1));

            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher is null)
            {
                return;
            }

            await dispatcher.InvokeAsync(() =>
            {
                var reply = _chatService.CreateAutoReply(_currentUser, chat.User, sentText);
                chat.ApplyLastMessage(reply, _currentUser.Id);

                if (ReferenceEquals(SelectedChat, chat))
                {
                    Messages.Add(new MessageViewModel(reply, false));
                    IsTyping = false;
                }
            });
        }
        catch (Exception)
        {
            if (ReferenceEquals(SelectedChat, chat))
            {
                IsTyping = false;
            }
        }
    }
}
