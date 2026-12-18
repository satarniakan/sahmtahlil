using Sahamtahlil.Domain.Common;

namespace Sahamtahlil.Host.Financials.Entities;

/// <summary>
/// مدل پولی تورم و نرخ ارز (منبع: فایل Session 9) — یک ردیف برای هر سال جلالی.
/// نقدینگی (هزار میلیارد ریال) و تولید ناخالص واقعی (میلیارد ریال) پایه‌های محاسبه‌اند؛
/// نرخ‌های رشد و خروجی مدل از همین‌ها مشتق می‌شوند.
/// </summary>
public class InflationYear : AuditableEntity
{
    /// <summary>سال جلالی (مثلاً ۱۴۰۳).</summary>
    public int Year { get; set; }

    /// <summary>مقدار نقدینگی پایان سال (هزار میلیارد ریال).</summary>
    public decimal Liquidity { get; set; }

    /// <summary>تولید ناخالص داخلی واقعی (میلیارد ریال، قیمت ثابت). ممکن است خالی باشد.</summary>
    public decimal? RealGdp { get; set; }

    /// <summary>
    /// نرخ رشد واقعی اقتصاد به‌صورت کسر (۰٫۰۳۲ = ۳٫۲٪). اگر خالی باشد از تولید سال قبل
    /// حساب می‌شود؛ وقتی سطح تولید به‌خاطر تغییر سال پایه قابل‌مقایسه نیست، این فیلد جایگزین است.
    /// </summary>
    public decimal? RealGdpGrowth { get; set; }

    /// <summary>نرخ ارز بازار (ریال به ازای هر دلار) — فقط برای مقایسه با نرخ مدل؛ اختیاری.</summary>
    public decimal? MarketFx { get; set; }

    /// <summary>پول (اسکناس، مسکوک و سپرده‌های دیداری) پایان سال (هزار میلیارد ریال)؛ اختیاری.</summary>
    public decimal? Money { get; set; }

    /// <summary>شبه‌پول (سپرده‌های مدت‌دار) پایان سال (هزار میلیارد ریال)؛ اختیاری.</summary>
    public decimal? QuasiMoney { get; set; }

    /// <summary>پایهٔ پولی پایان سال (هزار میلیارد ریال) — پولی که بانک مرکزی خلق می‌کند؛ اختیاری.</summary>
    public decimal? BaseMoney { get; set; }

    /// <summary>دادهٔ برآوردی است (نه قطعی).</summary>
    public bool IsEstimate { get; set; }
}
