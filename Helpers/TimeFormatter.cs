using System.Globalization;

namespace DatingApp.Helpers;

public static class TimeFormatter
{
    private static readonly CultureInfo Russian = CultureInfo.GetCultureInfo("ru-RU");

    /// <summary>Время в списке чатов: сегодня — часы, иначе дата.</summary>
    public static string ToChatTime(DateTime utc)
    {
        var local = utc.ToLocalTime();
        var today = DateTime.Today;

        if (local.Date == today)
        {
            return local.ToString("HH:mm", Russian);
        }

        if (local.Date == today.AddDays(-1))
        {
            return "вчера";
        }

        return local.Year == today.Year
            ? local.ToString("d MMM", Russian)
            : local.ToString("dd.MM.yyyy", Russian);
    }

    public static string ToMessageTime(DateTime utc) =>
        utc.ToLocalTime().ToString("HH:mm", Russian);

    /// <summary>Дата действия в истории просмотров.</summary>
    public static string ToHistoryTime(DateTime utc)
    {
        var local = utc.ToLocalTime();
        var today = DateTime.Today;

        if (local.Date == today)
        {
            return local.ToString("'сегодня', HH:mm", Russian);
        }

        if (local.Date == today.AddDays(-1))
        {
            return local.ToString("'вчера', HH:mm", Russian);
        }

        return local.Year == today.Year
            ? local.ToString("d MMM, HH:mm", Russian)
            : local.ToString("dd.MM.yyyy, HH:mm", Russian);
    }
}
