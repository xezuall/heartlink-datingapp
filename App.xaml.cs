using System.Windows;
using System.Windows.Media;
using DatingApp.Services;
using DatingApp.Views;
using Wpf.Ui.Appearance;
using Wpf.Ui.Controls;

namespace DatingApp;

public partial class App : Application
{
    public static AppServices Services { get; private set; } = null!;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ApplicationThemeManager.Apply(ApplicationTheme.Dark, WindowBackdropType.Mica, true);
        ApplicationAccentColorManager.Apply(
            Color.FromRgb(0xFF, 0x4E, 0x8C),
            ApplicationTheme.Dark,
            systemGlassColor: false,
            systemAccentColor: false);

        try
        {
            Services = new AppServices();
        }
        catch (Exception ex)
        {
            System.Windows.MessageBox.Show(
                "Не удалось инициализировать базу данных.\n\n" + ex.Message,
                "HeartLink — ошибка запуска",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Error);

            Shutdown(1);
            return;
        }

        DispatcherUnhandledException += (_, args) =>
        {
            System.Windows.MessageBox.Show(
                "Произошла непредвиденная ошибка:\n\n" + args.Exception.Message,
                "HeartLink",
                System.Windows.MessageBoxButton.OK,
                System.Windows.MessageBoxImage.Warning);
            args.Handled = true;
        };

        var loginWindow = new LoginWindow(Services);
        MainWindow = loginWindow;
        loginWindow.Show();
    }
}

