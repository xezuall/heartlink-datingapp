using System.Windows.Input;
using DatingApp.Models;
using DatingApp.Services;

namespace DatingApp.ViewModels;

/// <summary>Главная ViewModel: текущий пользователь и три раздела приложения.</summary>
public sealed class MainViewModel : ObservableObject
{
    private readonly User _currentUser;

    public MainViewModel(AppServices services, User currentUser)
    {
        _currentUser = currentUser;

        Discover = new DiscoverViewModel(services.Matches, services.History, currentUser);
        Chats = new ChatsViewModel(services.Chats, currentUser);
        Stats = new StatsViewModel(services.History, currentUser);
        Profile = new ProfileViewModel(services.Profiles, services.FileDialogs, currentUser);

        Discover.MatchHappened += _ => Chats.Reload();
        Discover.HistoryChanged += Stats.Reload;
        Stats.HistoryChanged += Discover.Reload;
        Profile.ProfileSaved += OnProfileSaved;
        Profile.LogoutRequested += () => LogoutRequested?.Invoke();

        LogoutCommand = new RelayCommand(() => LogoutRequested?.Invoke());
    }

    public event Action? LogoutRequested;

    public DiscoverViewModel Discover { get; }
    public ChatsViewModel Chats { get; }
    public StatsViewModel Stats { get; }
    public ProfileViewModel Profile { get; }

    public User CurrentUser => _currentUser;
    public string CurrentUserName => _currentUser.Name;
    public string CurrentUserInitials => _currentUser.Initials;
    public string CurrentUserPhotoPath => _currentUser.PhotoPath;
    public string CurrentUserDetails => $"{_currentUser.Age} лет · {_currentUser.City}";

    public ICommand LogoutCommand { get; }

    private void OnProfileSaved()
    {
        OnPropertyChanged(nameof(CurrentUserName));
        OnPropertyChanged(nameof(CurrentUserInitials));
        OnPropertyChanged(nameof(CurrentUserPhotoPath));
        OnPropertyChanged(nameof(CurrentUserDetails));
        Discover.RefreshCurrentCompatibility();
    }
}
