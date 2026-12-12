using System.Globalization;
using Sahamtahlil.Host.Financials.Entities;

namespace Sahamtahlil.Host.Financials.Services;

public static class FaDigits
{
    private static readonly char[] Persian = ['۰', '۱', '۲', '۳', '۴', '۵', '۶', '۷', '۸', '۹'];

    public static string Digits(string input) =>
        string.Concat(input.Select(c => c is >= '0' and <= '9' ? Persian[c - '0'] : c));

    public static string PeriodLabel(PeriodType type, int year, int month) =>
        $"{Digits($"{year}/{month:00}")} — {type.Title()}";

    public static (int Year, int Month) TodayJalali()
    {
        var calendar = new PersianCalendar();
        var today = DateTime.UtcNow.AddHours(3.5);
        return (calendar.GetYear(today), calendar.GetMonth(today));
    }
}
