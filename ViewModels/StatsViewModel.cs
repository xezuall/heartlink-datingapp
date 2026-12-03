using System.Collections.ObjectModel;
using System.Windows.Input;
using DatingApp.Models;
using DatingApp.Services;

namespace DatingApp.ViewModels;

/// <summary>Симпатии, история просмотров и сводная статистика пользователя.</summary>
public sealed class StatsViewModel : ObservableObject
{
    private readonly ProfileHistoryService _history;
    private readonly User _currentUser;

    private int _likesGiven;
    private int _mutualMatches;
    private int _messagesCount;
    private int _skippedCount;

    public StatsViewModel(ProfileHistoryService history, User currentUser)
    {
        _history = history;
        _currentUser = currentUser;

        History = [];
        ResetHistoryCommand = new RelayCommand(ResetHistory, () => SkippedCount > 0);

        Reload();
    }

    /// <summary>Пул кандидатов изменился — вкладке «Поиск анкет» нужно перечитаться.</summary>
    public event Action? HistoryChanged;

    public ObservableCollection<HistoryItemViewModel> History { get; }

    public bool HasHistory => History.Count > 0;

    public int HistoryCount => History.Count;

    public int LikesGiven
    {
        get => _likesGiven;
        private set => SetProperty(ref _likesGiven, value);
    }

    public int MutualMatches
    {
        get => _mutualMatches;
        private set => SetProperty(ref _mutualMatches, value);
    }

    public int MessagesCount
    {
        get => _messagesCount;
        private set => SetProperty(ref _messagesCount, value);
    }

    public int SkippedCount
    {
        get => _skippedCount;
        private set => SetProperty(ref _skippedCount, value);
    }

    public ICommand ResetHistoryCommand { get; }

    public void Reload()
    {
        var entries = _history.GetHistory(_currentUser.Id);

        History.Clear();
        foreach (var entry in entries)
        {
            History.Add(new HistoryItemViewModel(entry, ReturnToSearch));
        }

        var stats = _history.GetStatistics(_currentUser.Id);
        LikesGiven = stats.LikesGiven;
        MutualMatches = stats.MutualMatches;
        MessagesCount = stats.MessagesCount;
        SkippedCount = stats.SkippedCount;

        OnPropertyChanged(nameof(HasHistory));
        OnPropertyChanged(nameof(HistoryCount));
        CommandManager.InvalidateRequerySuggested();
    }

    private void ReturnToSearch(HistoryItemViewModel item)
    {
        if (!item.CanReturn)
        {
            return;
        }

        _history.ReturnToSearch(_currentUser.Id, item.TargetUser.Id);
        Reload();
        HistoryChanged?.Invoke();
    }

    private void ResetHistory()
    {
        _history.Reset(_currentUser.Id);
        Reload();
        HistoryChanged?.Invoke();
    }
}
