using Sahamtahlil.Domain.Common;

namespace Sahamtahlil.Host.Financials.Entities;

/// <summary>
/// نقدینگی ماهانه (منبع: فایل «نقدینگی و دلار ماهانه از ۱۳۸۰ تا ۱۴۰۲») — یک ردیف برای هر ماه جلالی.
/// مقادیر در واحد هزار میلیارد ریال ذخیره می‌شوند (مطابق واحد جداول سالانه؛ فایل مرجع میلیارد ریال است).
/// پول و شبه‌پول دو ماه آخر ۱۴۰۳ در فایل مرجع خالی است، به‌همین دلیل nullable‌اند.
/// </summary>
public class LiquidityMonth : AuditableEntity
{
    /// <summary>سال جلالی (مثلاً ۱۴۰۳).</summary>
    public int Year { get; set; }

    /// <summary>ماه جلالی (۱ تا ۱۲).</summary>
    public int Month { get; set; }

    /// <summary>پول (اسکناس، مسکوک و سپرده‌های دیداری) پایان ماه (هزار میلیارد ریال)؛ ممکن است خالی باشد.</summary>
    public decimal? Money { get; set; }

    /// <summary>شبه‌پول (سپرده‌های مدت‌دار) پایان ماه (هزار میلیارد ریال)؛ ممکن است خالی باشد.</summary>
    public decimal? QuasiMoney { get; set; }

    /// <summary>نقدینگی (پول + شبه‌پول) پایان ماه (هزار میلیارد ریال).</summary>
    public decimal? Liquidity { get; set; }

    /// <summary>نرخ دلار بازار در پایان ماه (ریال به ازای هر دلار).</summary>
    public decimal? MarketFx { get; set; }
}

/// <summary>ردیف ماه به‌همراه سیگنال‌های مشتق‌شده برای نمایش و نمودار.</summary>
public sealed record LiquidityMonthView(LiquidityMonth Row)
{
    public int Year => Row.Year;
    public int Month => Row.Month;
    public decimal? Money => Row.Money;
    public decimal? QuasiMoney => Row.QuasiMoney;
    public decimal? Liquidity => Row.Liquidity;
    public decimal? MarketFx => Row.MarketFx;

    /// <summary>نسبت پول به کل نقدینگی (M1/M2) به‌صورت کسر (۰٫۱۲ = ۱۲٪)؛ سیگنال پیشروی کلاس.</summary>
    public decimal? Ratio => Money is not null && Liquidity is not null && Liquidity != 0
        ? Money / Liquidity
        : null;

    /// <summary>نقدینگی دلاری پایان ماه (میلیارد دلار) — مبنای «قاعدهٔ صد میلیارد دلار».</summary>
    public decimal? LiquidityInUsd => Liquidity is not null && MarketFx is not null && MarketFx != 0
        ? Liquidity * 1000 / MarketFx
        : null;
}
