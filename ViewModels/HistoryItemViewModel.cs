using System.Windows.Input;
using System.Windows.Media;
using DatingApp.Helpers;
using DatingApp.Models;

namespace DatingApp.ViewModels;

/// <summary>Строка истории просмотров на вкладке статистики.</summary>
public sealed class HistoryItemViewModel : ObservableObject
{
    private static readonly Brush LikeBackground =
        new SolidColorBrush(Color.FromArgb(0x26, 0xFF, 0x4E, 0x8C));

    private static readonly Brush LikeForeground =
        new SolidColorBrush(Color.FromRgb(0xFF, 0xC2, 0xD3));

    private static readonly Brush SkipBackground =
        new SolidColorBrush(Color.FromArgb(0x1A, 0xFF, 0xFF, 0xFF));

    private static readonly Brush SkipForeground =
        new SolidColorBrush(Color.FromArgb(0xC7, 0xFF, 0xFF, 0xFF));

    private readonly Like _entry;

    public HistoryItemViewModel(Like entry, Action<HistoryItemViewModel> onReturn)
    {
        _entry = entry;
        ReturnCommand = new RelayCommand(() => onReturn(this), () => CanReturn);
    }

    public User TargetUser => _entry.TargetUser;

    public bool IsLike => _entry.IsLike;

    public bool CanReturn => !_entry.IsLike;

    public string ActionText => IsLike ? "Лайк" : "Пропуск";

    public string CreatedAtText => TimeFormatter.ToHistoryTime(_entry.CreatedAt);

    public Brush ActionBackground => IsLike ? LikeBackground : SkipBackground;

    public Brush ActionForeground => IsLike ? LikeForeground : SkipForeground;

    public ICommand ReturnCommand { get; }
}
