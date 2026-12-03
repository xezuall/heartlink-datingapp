using System.Windows;
using DatingApp.Models;
using DatingApp.Services;
using DatingApp.ViewModels;
using DatingApp.Views.Pages;
using Wpf.Ui.Controls;

namespace DatingApp.Views;

public partial class MainWindow : FluentWindow
{
    private readonly AppServices _services;
    private readonly MainViewModel _viewModel;
    private bool _navigationInitialized;
    private bool _isLoggingOut;

    public MainWindow(AppServices services, User currentUser)
    {
        InitializeComponent();

        _services = services;
        _viewModel = new MainViewModel(services, currentUser);
        DataContext = _viewModel;

        _viewModel.LogoutRequested += OnLogoutRequested;

        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    /// <summary>Переход по тегу — используется навигацией и сервисом скриншотов.</summary>
    public bool NavigateTo(string tag) => RootNavigation.Navigate(tag);

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_navigationInitialized)
        {
            return;
        }

        _navigationInitialized = true;

        RootNavigation.SetPageProviderService(new AppPageProvider(_viewModel));

        if (!RootNavigation.Navigate("discover"))
        {
            RootNavigation.Navigate(typeof(DiscoverPage));
        }
    }

    private void Logout_Click(object sender, RoutedEventArgs e) =>
        _viewModel.LogoutCommand.Execute(null);

    private void OnLogoutRequested()
    {
        if (_isLoggingOut)
        {
            return;
        }

        _isLoggingOut = true;

        var loginWindow = new LoginWindow(_services);
        Application.Current.MainWindow = loginWindow;
        loginWindow.Show();
        Close();
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _viewModel.LogoutRequested -= OnLogoutRequested;
    }
}
