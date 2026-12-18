using Sahamtahlil.Host.Financials.Data;
using Sahamtahlil.Host.Financials.Entities;

namespace Sahamtahlil.Host.Financials.Services;

/// <summary>
/// سیگنال ماهانهٔ نقدینگی: نسبت پول به کل نقدینگی (M1/M2) به‌عنوان سیگنال پیشرو و
/// نقدینگی دلاری به‌عنوان مبنای «قاعدهٔ صد میلیارد دلار» (جلسهٔ نهم، بخش ۵).
/// داده‌ها فقط خواندنی‌اند و از فایل مرجع با migration seed می‌شوند.
/// </summary>
public sealed class LiquiditySignalService
{
    private readonly IFinancialsUnitOfWork _uow;

    public LiquiditySignalService(IFinancialsUnitOfWork uow) => _uow = uow;

    public async Task<List<LiquidityMonthView>> GetAllAsync()
    {
        var rows = await _uow.LiquidityMonths.GetAllAsync();
        return rows.Select(r => new LiquidityMonthView(r)).ToList();
    }
}

/// <summary>عنوان فارسی ماه‌های جلالی؛ در جدول و برچسب نمودار استفاده می‌شود.</summary>
public static class JalaliMonths
{
    public static readonly string[] Names =
    [
        "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
        "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند"
    ];

    public static string Name(int month) => month is >= 1 and <= 12 ? Names[month - 1] : month.ToString();
}
