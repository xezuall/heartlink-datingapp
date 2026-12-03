using DatingApp.ViewModels;
using DatingApp.Views.Pages;
using Wpf.Ui.Abstractions;

namespace DatingApp.Views;

/// <summary>
/// Создаёт страницы для NavigationView и передаёт им общие ViewModel.
/// </summary>
public sealed class AppPageProvider : INavigationViewPageProvider
{
    private readonly MainViewModel _viewModel;

    public AppPageProvider(MainViewModel viewModel)
    {
        _viewModel = viewModel;
    }

    public object? GetPage(Type pageType)
    {
        if (pageType == typeof(DiscoverPage))
        {
            return new DiscoverPage(_viewModel.Discover);
        }

        if (pageType == typeof(ChatsPage))
        {
            return new ChatsPage(_viewModel.Chats);
        }

        if (pageType == typeof(StatsPage))
        {
            return new StatsPage(_viewModel.Stats);
        }

        if (pageType == typeof(ProfilePage))
        {
            return new ProfilePage(_viewModel.Profile);
        }

        return null;
    }
}
