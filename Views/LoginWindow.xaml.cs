using System.Windows;
using DatingApp.Models;
using DatingApp.Services;
using DatingApp.ViewModels;
using Wpf.Ui.Controls;

namespace DatingApp.Views;

public partial class LoginWindow : FluentWindow
{
    private readonly AppServices _services;
    private readonly LoginViewModel _viewModel;
    private bool _isOpeningMainWindow;

    public LoginWindow(AppServices services)
    {
        InitializeComponent();

        _services = services;
        _viewModel = new LoginViewModel(services.Auth);
        DataContext = _viewModel;
        _viewModel.LoginSucceeded += OnLoginSucceeded;

        Loaded += (_, _) => EmailBox.Focus();
        Closed += (_, _) => _viewModel.LoginSucceeded -= OnLoginSucceeded;
    }

    private void PasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (sender is Wpf.Ui.Controls.PasswordBox passwordBox)
        {
            _viewModel.Password = passwordBox.Password;
        }
    }

    private void ConfirmPasswordInput_PasswordChanged(object sender, RoutedEventArgs e)
    {
        if (sender is Wpf.Ui.Controls.PasswordBox passwordBox)
        {
            _viewModel.ConfirmPassword = passwordBox.Password;
        }
    }

    private void OnLoginSucceeded(User user)
    {
        if (_isOpeningMainWindow)
        {
            return;
        }

        _isOpeningMainWindow = true;

        var mainWindow = new MainWindow(_services, user);
        Application.Current.MainWindow = mainWindow;
        mainWindow.Show();
        Close();
    }
}
