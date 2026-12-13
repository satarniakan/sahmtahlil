using Sahamtahlil.Domain.Common;
using Sahamtahlil.Host.Financials.Services;

namespace Sahamtahlil.Host.Financials.Entities;

/// <summary>
/// شامخ ماهانه (شاخص مدیران خرید، طرح مرکز پژوهش‌های اتاق ایران). دادهٔ کلانِ کشوری است
/// و به هیچ شرکتی وابسته نیست؛ هر رکورد یک ماه شمسی.
/// </summary>
public class ShamekhReport : AuditableEntity
{
    public int PeriodYear { get; set; }
    public int PeriodMonth { get; set; }

    /// <summary>شمارهٔ دورهٔ گزارش اتاق (مثلاً ۹۷)؛ فقط برای ارجاع.</summary>
    public int? PeriodNo { get; set; }

    /// <summary>شامخ کل اقتصاد (تعدیل‌شدهٔ فصلی) — مبنای تحلیل روند.</summary>
    public decimal HeadlineAdjusted { get; set; }

    /// <summary>شامخ کل اقتصاد (بدون تعدیل فصلی).</summary>
    public decimal? HeadlineUnadjusted { get; set; }

    /// <summary>شامخ بخش صنعت (تعدیل‌شدهٔ فصلی).</summary>
    public decimal? IndustryAdjusted { get; set; }

    /// <summary>شامخ بخش صنعت (بدون تعدیل فصلی).</summary>
    public decimal? IndustryUnadjusted { get; set; }

    public string? SourceUrl { get; set; }
    public string? Note { get; set; }
}

/// <summary>تفسیر سطح شامخ در یک ماه.</summary>
public enum ShamekhStatus
{
    Worse = -1,
    Unchanged = 0,
    Better = 1
}

public static class ShamekhStatusInfo
{
    /// <summary>زیر ۵۰ بدتر، برابر ۵۰ بدون تغییر، بالای ۵۰ بهتر.</summary>
    public static ShamekhStatus Classify(decimal value) =>
        value > 50m ? ShamekhStatus.Better : value < 50m ? ShamekhStatus.Worse : ShamekhStatus.Unchanged;

    public static string Title(ShamekhStatus status) => status switch
    {
        ShamekhStatus.Better => "بهتر",
        ShamekhStatus.Unchanged => "بدون تغییر",
        _ => "بدتر"
    };

    public static string BadgeClass(ShamekhStatus status) => status switch
    {
        ShamekhStatus.Better => "text-bg-success",
        ShamekhStatus.Unchanged => "text-bg-secondary",
        _ => "text-bg-danger"
    };
}

public static class ShamekhMonths
{
    public static readonly string[] Names =
    [
        "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
        "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند"
    ];

    public static string Name(int month) =>
        month is >= 1 and <= 12 ? Names[month - 1] : month.ToString();

    public static string PeriodLabel(int year, int month) =>
        $"{Name(month)} {FaDigits.Digits(year.ToString())}";

    public static (int Year, int Month) Previous(int year, int month) =>
        month == 1 ? (year - 1, 12) : (year, month - 1);

    public static int Key(int year, int month) => year * 12 + (month - 1);
}
