using Sahamtahlil.Domain.Common;

namespace Sahamtahlil.Host.Financials.Entities;

/// <summary>
/// تراز پرداخت کشور — یک ردیف برای هر سال جلالی. اقلام پایه ذخیره می‌شوند و
/// مجموع‌ها و ترازها (صادرات/واردات کالا و خدمات، تراز تجاری، تراز حساب جاری)
/// از همین‌ها مشتق می‌شوند (همان قاعدهٔ فایل «حساب-جاری-تجارت-سرمایه»).
/// </summary>
public class BopYear : AuditableEntity
{
    /// <summary>سال جلالی (مثلاً ۱۴۰۳).</summary>
    public int Year { get; set; }

    /// <summary>صادرات کالا.</summary>
    public decimal GoodsExports { get; set; }

    /// <summary>واردات کالا.</summary>
    public decimal GoodsImports { get; set; }

    /// <summary>صادرات خدمات (ارقام اعشاری مبدأ حفظ می‌شود).</summary>
    public decimal ServicesExports { get; set; }

    /// <summary>واردات خدمات (ارقام اعشاری مبدأ حفظ می‌شود).</summary>
    public decimal ServicesImports { get; set; }

    /// <summary>صادرات نفت و گاز.</summary>
    public decimal OilGasExports { get; set; }

    /// <summary>صادرات غیرنفتی.</summary>
    public decimal NonOilExports { get; set; }

    /// <summary>خالص ورود سرمایه (ممکن است منفی باشد).</summary>
    public decimal NetCapitalInflow { get; set; }
}

/// <summary>ردیف سال به‌همراه اقلام مشتق‌شده برای نمایش و نمودار.</summary>
public sealed record BopYearView(BopYear Row)
{
    public int Year => Row.Year;
    public decimal GoodsExports => Row.GoodsExports;
    public decimal GoodsImports => Row.GoodsImports;
    public decimal ServicesExports => Row.ServicesExports;
    public decimal ServicesImports => Row.ServicesImports;
    public decimal OilGasExports => Row.OilGasExports;
    public decimal NonOilExports => Row.NonOilExports;
    public decimal NetCapitalInflow => Row.NetCapitalInflow;

    /// <summary>صادرات کالا و خدمات.</summary>
    public decimal TotalExports => Row.GoodsExports + Row.ServicesExports;

    /// <summary>واردات کالا و خدمات.</summary>
    public decimal TotalImports => Row.GoodsImports + Row.ServicesImports;

    /// <summary>تراز تجاری = صادرات کالا منهای واردات کالا.</summary>
    public decimal TradeBalance => Row.GoodsExports - Row.GoodsImports;

    /// <summary>تراز حساب جاری = صادرات کالا و خدمات منهای واردات کالا و خدمات.</summary>
    public decimal CurrentAccountBalance => TotalExports - TotalImports;
}
