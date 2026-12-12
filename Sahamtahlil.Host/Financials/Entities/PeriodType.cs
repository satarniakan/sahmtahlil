namespace Sahamtahlil.Host.Financials.Entities;

/// <summary>نوع دورهٔ گزارش؛ مقدار عددی همان طول دوره به ماه است.</summary>
public enum PeriodType
{
    Monthly = 1,
    ThreeMonth = 3,
    HalfYear = 6,
    NineMonth = 9,
    Annual = 12
}

public static class PeriodTypeInfo
{
    public static readonly IReadOnlyList<PeriodType> All =
        [PeriodType.Monthly, PeriodType.ThreeMonth, PeriodType.HalfYear, PeriodType.NineMonth, PeriodType.Annual];

    public static string Title(this PeriodType type) => type switch
    {
        PeriodType.Monthly => "ماهانه",
        PeriodType.ThreeMonth => "سه ماهه",
        PeriodType.HalfYear => "شش ماهه",
        PeriodType.NineMonth => "نه ماهه",
        PeriodType.Annual => "سالانه",
        _ => "نامشخص"
    };

    /// <summary>ماه‌های مجازِ پایان دوره برای هر نوع (ماه‌های ۱ تا ۱۲ سال مالی).</summary>
    public static IReadOnlyList<int> ValidEndMonths(this PeriodType type) => type switch
    {
        PeriodType.Monthly => [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12],
        PeriodType.ThreeMonth => [3, 6, 9, 12],
        PeriodType.HalfYear => [6, 12],
        PeriodType.NineMonth => [9],
        PeriodType.Annual => [12],
        _ => []
    };
}
