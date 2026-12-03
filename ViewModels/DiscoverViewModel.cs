using System.Collections.ObjectModel;
using System.Windows.Input;
using DatingApp.Models;
using DatingApp.Services;

namespace DatingApp.ViewModels;

/// <summary>Поиск анкет, фильтры, совместимость и лайки.</summary>
public sealed class DiscoverViewModel : ObservableObject
{
    private readonly MatchService _matches;
    private readonly ProfileHistoryService _history;
    private readonly User _currentUser;
    private readonly Queue<User> _queue = new();

    private User? _currentCandidate;
    private int _compatibility;
    private int _totalCandidates;
    private string _sharedInterestsText = string.Empty;
    private string _selectedCity = AllCities;
    private double _minAge = 18;
    private double _maxAge = 35;

    public const string AllCities = "Все города";

    public DiscoverViewModel(
        MatchService matches,
        ProfileHistoryService history,
        User currentUser)
    {
        _matches = matches;
        _history = history;
        _currentUser = currentUser;

        Cities = [AllCities];
        foreach (var city in matches.GetCities())
        {
            Cities.Add(city);
        }

        ApplyFiltersCommand = new RelayCommand(LoadCandidates);
        ResetFiltersCommand = new RelayCommand(ResetFilters);
        ResetHistoryCommand = new RelayCommand(ResetHistory);
        LikeCommand = new RelayCommand(Like, () => CurrentCandidate is not null);
        SkipCommand = new RelayCommand(Skip, () => CurrentCandidate is not null);

        LoadCandidates();
    }

    /// <summary>Событие для показа красивого уведомления «Это взаимно!».</summary>
    public event Action<User>? MatchHappened;

    /// <summary>История или пул кандидатов изменились — статистике нужно обновиться.</summary>
    public event Action? HistoryChanged;

    public ObservableCollection<string> Cities { get; }

    public User? CurrentCandidate
    {
        get => _currentCandidate;
        private set
        {
            if (SetProperty(ref _currentCandidate, value))
            {
                OnPropertyChanged(nameof(HasCandidate));
                OnPropertyChanged(nameof(IsEmpty));
                OnPropertyChanged(nameof(RemainingCount));
                OnPropertyChanged(nameof(RemainingText));
            }
        }
    }

    public bool HasCandidate => CurrentCandidate is not null;
    public bool IsEmpty => CurrentCandidate is null;

    public int RemainingCount => _queue.Count + (CurrentCandidate is not null ? 1 : 0);

    public string RemainingText => $"Осталось анкет: {RemainingCount}";

    public string RemainingHint => $"из {_totalCandidates} в подборке";

    public int Compatibility
    {
        get => _compatibility;
        private set
        {
            if (SetProperty(ref _compatibility, value))
            {
                OnPropertyChanged(nameof(CompatibilityText));
                OnPropertyChanged(nameof(CompatibilityPercentText));
            }
        }
    }

    public string CompatibilityText => $"Совместимость: {Compatibility}%";

    public string CompatibilityPercentText => $"{Compatibility}%";

    public string SharedInterestsText
    {
        get => _sharedInterestsText;
        private set
        {
            if (SetProperty(ref _sharedInterestsText, value))
            {
                OnPropertyChanged(nameof(HasSharedInterests));
            }
        }
    }

    public bool HasSharedInterests => !string.IsNullOrWhiteSpace(SharedInterestsText);

    public string SelectedCity
    {
        get => _selectedCity;
        set => SetProperty(ref _selectedCity, value);
    }

    public double MinAge
    {
        get => _minAge;
        set
        {
            var normalized = Math.Clamp(value, 18, 60);
            if (SetProperty(ref _minAge, normalized))
            {
                if (MaxAge < normalized)
                {
                    MaxAge = normalized;
                }

                OnPropertyChanged(nameof(AgeRangeText));
            }
        }
    }

    public double MaxAge
    {
        get => _maxAge;
        set
        {
            var normalized = Math.Clamp(value, 18, 60);
            if (SetProperty(ref _maxAge, normalized))
            {
                if (MinAge > normalized)
                {
                    MinAge = normalized;
                }

                OnPropertyChanged(nameof(AgeRangeText));
            }
        }
    }

    public string AgeRangeText => $"{MinAge:F0}–{MaxAge:F0} лет";

    public ICommand ApplyFiltersCommand { get; }
    public ICommand ResetFiltersCommand { get; }
    public ICommand ResetHistoryCommand { get; }
    public ICommand LikeCommand { get; }
    public ICommand SkipCommand { get; }

    /// <summary>Перечитывает пул (например, после возврата пропущенной анкеты из статистики).</summary>
    public void Reload() => LoadCandidates();

    public void RefreshCurrentCompatibility()
    {
        if (CurrentCandidate is null)
        {
            return;
        }

        Compatibility = MatchService.CalculateCompatibility(_currentUser, CurrentCandidate);
        UpdateSharedInterests();
    }

    private void LoadCandidates()
    {
        _queue.Clear();

        var city = string.Equals(SelectedCity, AllCities, StringComparison.OrdinalIgnoreCase)
            ? null
            : SelectedCity;

        var min = (int)Math.Min(MinAge, MaxAge);
        var max = (int)Math.Max(MinAge, MaxAge);

        foreach (var candidate in _matches.GetCandidates(_currentUser, city, min, max))
        {
            _queue.Enqueue(candidate);
        }

        _totalCandidates = _queue.Count;
        OnPropertyChanged(nameof(RemainingHint));
        ShowNext();
    }

    private void ResetFilters()
    {
        SelectedCity = AllCities;
        MinAge = 18;
        MaxAge = 35;
        LoadCandidates();
    }

    private void ResetHistory()
    {
        _history.Reset(_currentUser.Id);
        LoadCandidates();
        HistoryChanged?.Invoke();
    }

    private void Like()
    {
        var candidate = CurrentCandidate;
        if (candidate is null)
        {
            return;
        }

        var result = _matches.Like(_currentUser, candidate);
        ShowNext();
        HistoryChanged?.Invoke();

        if (result.IsMatch && result.MatchedUser is not null)
        {
            MatchHappened?.Invoke(result.MatchedUser);
        }
    }

    private void Skip()
    {
        var candidate = CurrentCandidate;
        if (candidate is null)
        {
            return;
        }

        _matches.Pass(_currentUser, candidate);
        ShowNext();
        HistoryChanged?.Invoke();
    }

    private void ShowNext()
    {
        if (_queue.TryDequeue(out var next))
        {
            CurrentCandidate = next;
            Compatibility = MatchService.CalculateCompatibility(_currentUser, next);
            UpdateSharedInterests();
        }
        else
        {
            CurrentCandidate = null;
            Compatibility = 0;
            SharedInterestsText = string.Empty;
        }
    }

    private void UpdateSharedInterests()
    {
        if (CurrentCandidate is null)
        {
            SharedInterestsText = string.Empty;
            return;
        }

        var shared = MatchService.GetSharedInterests(_currentUser, CurrentCandidate);
        SharedInterestsText = shared.Count > 0
            ? $"Общие интересы: {string.Join(", ", shared)}"
            : string.Empty;
    }
}
