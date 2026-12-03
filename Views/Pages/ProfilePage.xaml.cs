using System.Windows.Controls;
using DatingApp.ViewModels;

namespace DatingApp.Views.Pages;

public partial class ProfilePage : Page
{
    public ProfilePage(ProfileViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}
