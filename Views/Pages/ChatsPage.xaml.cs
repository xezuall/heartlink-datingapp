using System.Collections.Specialized;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using DatingApp.ViewModels;

namespace DatingApp.Views.Pages;

public partial class ChatsPage : Page
{
    private readonly ChatsViewModel _viewModel;
    private INotifyCollectionChanged? _messagesCollection;
    private INotifyPropertyChanged? _viewModelNotifier;
    private bool _subscribed;

    public ChatsPage(ChatsViewModel viewModel)
    {
        InitializeComponent();

        _viewModel = viewModel;
        DataContext = viewModel;

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (_subscribed)
        {
            return;
        }

        _subscribed = true;

        _messagesCollection = _viewModel.Messages;
        _messagesCollection.CollectionChanged += Messages_CollectionChanged;

        _viewModelNotifier = _viewModel;
        _viewModelNotifier.PropertyChanged += ViewModel_PropertyChanged;

        ScrollToEnd();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        if (!_subscribed)
        {
            return;
        }

        _subscribed = false;

        if (_messagesCollection is not null)
        {
            _messagesCollection.CollectionChanged -= Messages_CollectionChanged;
        }

        if (_viewModelNotifier is not null)
        {
            _viewModelNotifier.PropertyChanged -= ViewModel_PropertyChanged;
        }
    }

    private void Messages_CollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => ScrollToEnd();

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ChatsViewModel.SelectedChat) or nameof(ChatsViewModel.IsTyping))
        {
            ScrollToEnd();
        }
    }

    private void ScrollToEnd()
    {
        Dispatcher.BeginInvoke(
            new Action(() => MessagesScroll.ScrollToEnd()),
            DispatcherPriority.Background);
    }

    private void MessageInput_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key != Key.Enter || Keyboard.Modifiers.HasFlag(ModifierKeys.Shift))
        {
            return;
        }

        if (_viewModel.SendCommand.CanExecute(null))
        {
            _viewModel.SendCommand.Execute(null);
        }

        e.Handled = true;
    }
}
