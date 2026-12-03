using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using DatingApp.Models;
using DatingApp.ViewModels;

namespace DatingApp.Views.Pages;

public partial class DiscoverPage : Page
{
    private readonly DiscoverViewModel _viewModel;
    private readonly DispatcherTimer _autoCloseTimer;

    public DiscoverPage(DiscoverViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        DataContext = viewModel;

        _autoCloseTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(3.8),
        };
        _autoCloseTimer.Tick += (_, _) => HideMatch();

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _viewModel.MatchHappened -= OnMatchHappened;
        _viewModel.MatchHappened += OnMatchHappened;
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _viewModel.MatchHappened -= OnMatchHappened;
        _autoCloseTimer.Stop();
    }

    private void OnMatchHappened(User user)
    {
        if (!Dispatcher.CheckAccess())
        {
            Dispatcher.Invoke(() => OnMatchHappened(user));
            return;
        }

        MatchNameText.Text = $"{user.Name} тоже вас лайкнул(а).";
        MatchOverlay.BeginAnimation(OpacityProperty, null);
        MatchOverlay.Opacity = 0;
        MatchOverlay.Visibility = Visibility.Visible;
        MatchScale.ScaleX = 0.88;
        MatchScale.ScaleY = 0.88;

        var storyboard = new Storyboard();

        var fade = new DoubleAnimation(0, 1, TimeSpan.FromMilliseconds(220));
        Storyboard.SetTarget(fade, MatchOverlay);
        Storyboard.SetTargetProperty(fade, new PropertyPath(OpacityProperty));

        var scaleX = new DoubleAnimation(0.88, 1, TimeSpan.FromMilliseconds(340))
        {
            EasingFunction = new BackEase { Amplitude = 0.35, EasingMode = EasingMode.EaseOut },
        };
        Storyboard.SetTarget(scaleX, MatchScale);
        Storyboard.SetTargetProperty(scaleX, new PropertyPath(ScaleTransform.ScaleXProperty));

        var scaleY = new DoubleAnimation(0.88, 1, TimeSpan.FromMilliseconds(340))
        {
            EasingFunction = new BackEase { Amplitude = 0.35, EasingMode = EasingMode.EaseOut },
        };
        Storyboard.SetTarget(scaleY, MatchScale);
        Storyboard.SetTargetProperty(scaleY, new PropertyPath(ScaleTransform.ScaleYProperty));

        storyboard.Children.Add(fade);
        storyboard.Children.Add(scaleX);
        storyboard.Children.Add(scaleY);
        storyboard.Begin();

        _autoCloseTimer.Stop();
        _autoCloseTimer.Start();
    }

    private void DismissMatch_Click(object sender, RoutedEventArgs e) => HideMatch();

    private void HideMatch()
    {
        _autoCloseTimer.Stop();

        if (MatchOverlay.Visibility != Visibility.Visible)
        {
            return;
        }

        var fadeOut = new DoubleAnimation(MatchOverlay.Opacity, 0, TimeSpan.FromMilliseconds(180));
        fadeOut.Completed += (_, _) =>
        {
            MatchOverlay.Visibility = Visibility.Collapsed;
            MatchOverlay.Opacity = 0;
        };

        MatchOverlay.BeginAnimation(OpacityProperty, fadeOut);
    }
}
