using System.Windows.Controls;
using DatingApp.ViewModels;

namespace DatingApp.Views.Pages;

public partial class StatsPage : Page
{
    public StatsPage(StatsViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;

        // Статистика должна быть актуальной при каждом открытии вкладки:
        // сообщения и история могли измениться на других экранах.
        Loaded += (_, _) => viewModel.Reload();
    }
}
