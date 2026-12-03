using System.Windows;
using System.Windows.Media.Animation;

namespace DatingApp.Views;

public partial class SplashScreen : Window
{
    public SplashScreen()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        var progress = new DoubleAnimation(0, ProgressTrack.Width, TimeSpan.FromMilliseconds(1400))
        {
            EasingFunction = new CubicEase { EasingMode = EasingMode.EaseInOut },
        };

        ProgressFill.BeginAnimation(WidthProperty, progress);

        var status = new DoubleAnimation(0.45, 1, TimeSpan.FromMilliseconds(700))
        {
            AutoReverse = true,
            RepeatBehavior = RepeatBehavior.Forever,
            EasingFunction = new SineEase { EasingMode = EasingMode.EaseInOut },
        };

        StatusText.BeginAnimation(OpacityProperty, status);
    }
}
