using System.Globalization;
using Sahamtahlil.Domain.Exceptions;
using Sahamtahlil.Host.Financials.Data;
using Sahamtahlil.Host.Financials.Entities;
using Sahamtahlil.Host.Services;

namespace Sahamtahlil.Host.Financials.Services;

/// <summary>
/// پارامترهای ثابت مدل از فایل Session 9 — نرخ پایهٔ ۱۳۷۱ و اجزای تورم دلار.
/// </summary>
public static class InflationModelParams
{
    public const int BaseYear = 1371;
    public const decimal BaseFxRate = 149m;

    /// <summary>میانگین تورم آمریکا (کسر).</summary>
    public const decimal UsInflation = 0.02609393939393939m;

    /// <summary>سهم اقتصاد آمریکا از اقتصاد جهان (کسر).</summary>
    public const decimal UsWorldShare = 0.2611m;

    /// <summary>میانگین تورم جهان (کسر).</summary>
    public const decimal WorldInflation = 0.04574242424242424m;

    /// <summary>نسبت تجارت جهان به تولید جهان (کسر).</summary>
    public const decimal WorldTradeToGdp = 0.5235031250000002m;

    /// <summary>سهم دلار از ابزارهای پرداخت بین‌المللی (کسر).</summary>
    public const decimal DollarShare = 0.68455m;

    /// <summary>
    /// تورم دلار = تورم آمریکا + (تورم جهان × نسبت تجارت به تولید × سهم دلار × (۱ − سهم اقتصاد آمریکا)).
    /// </summary>
    public static decimal DollarInflation =>
        UsInflation + WorldInflation * WorldTradeToGdp * DollarShare * (1m - UsWorldShare);
}

/// <summary>ردیف نمایشی یک سال به‌همراه نرخ‌های رشد حل‌شده و نرخ ارز مدل.</summary>
public sealed record InflationYearView(
    InflationYear Row,
    decimal? LiquidityGrowth,
    decimal? GdpGrowth,
    decimal? ModelFx)
{
    public int Year => Row.Year;
    public decimal Liquidity => Row.Liquidity;
    public decimal? RealGdp => Row.RealGdp;
    public decimal? MarketFx => Row.MarketFx;
    public bool IsEstimate => Row.IsEstimate;
}

/// <summary>خروجی زنجیرهٔ محاسبهٔ مدل برای همهٔ سال‌ها.</summary>
public sealed class InflationModelResult
{
    public required IReadOnlyList<InflationYearView> Rows { get; init; }
    public int LatestYear { get; init; }
    /// <summary>فاصلهٔ سال‌ها از سال پایه (۱۴۰۳ − ۱۳۷۱ = ۳۲).</summary>
    public int YearsSpan { get; init; }
    /// <summary>متوسط رشد نقدینگی (M dot) روی سال‌های بعد از ۱۳۷۱.</summary>
    public decimal MoneyGrowthAvg { get; init; }
    /// <summary>متوسط رشد واقعی اقتصاد (Y dot) روی سال‌های بعد از ۱۳۷۱.</summary>
    public decimal GdpGrowthAvg { get; init; }
    /// <summary>تورم (P dot = M dot − Y dot).</summary>
    public decimal PriceGrowth { get; init; }
    public decimal DollarInflation { get; init; }
    /// <summary>خالص تورم = P dot − تورم دلار.</summary>
    public decimal NetInflation { get; init; }
    /// <summary>ضریب انباشت (۱ + خالص تورم) به توان YearsSpan.</summary>
    public decimal Multiplier { get; init; }
    /// <summary>نرخ ارز مدل برای آخرین سال: ۱۴۹ × ضریب.</summary>
    public decimal ModelFx { get; init; }
}

/// <summary>مدل ورودی/ویرایش یک سال — چیزی که کاربر در پنل وارد می‌کند.</summary>
public class InflationYearFormModel
{
    public int Id { get; set; }
    public int Year { get; set; }

    /// <summary>حالت برآورد میان‌سال: به‌جای پایان سال، نقدینگی تا ماه مشخص داده می‌شود.</summary>
    public bool MidYearEstimate { get; set; }
    public decimal? Liquidity { get; set; }
    public decimal? MidYearLiquidity { get; set; }
    public int? MidYearMonth { get; set; }

    /// <summary>سطح تولید ناخالص واقعی (میلیارد ریال).</summary>
    public decimal? RealGdp { get; set; }

    /// <summary>نرخ رشد واقعی اقتصاد به‌صورت درصد (مثلاً ۳٫۲) — وقتی سطح‌ها قابل‌مقایسه نیستند.</summary>
    public decimal? GdpGrowthPercent { get; set; }

    /// <summary>نرخ ارز بازار (ریال به ازای هر دلار) — فقط برای مقایسه.</summary>
    public decimal? MarketFx { get; set; }

    public bool IsEstimate { get; set; }
}

/// <summary>
/// سرویس مدل پولی تورم و نرخ ارز: نگهداری داده‌های سالانه و زنجیرهٔ محاسبهٔ
/// رشد نقدینگی/اقتصاد، تورم، خالص تورم و نرخ ارز مدل.
/// </summary>
public sealed class InflationModelService
{
    private readonly IFinancialsUnitOfWork _uow;

    public InflationModelService(IFinancialsUnitOfWork uow) => _uow = uow;

    public async Task<InflationModelResult> GetModelAsync()
    {
        var rows = await _uow.InflationYears.GetAllAsync();
        var byYear = rows.ToDictionary(r => r.Year);

        var growths = new List<(InflationYear Row, decimal? LiquidityGrowth, decimal? GdpGrowth)>();
        foreach (var row in rows)
        {
            decimal? liquidityGrowth = null;
            if (byYear.TryGetValue(row.Year - 1, out var prev) && prev.Liquidity > 0)
                liquidityGrowth = (row.Liquidity - prev.Liquidity) / prev.Liquidity;

            var gdpGrowth = row.RealGdpGrowth;
            if (gdpGrowth is null && row.RealGdp is not null
                && byYear.TryGetValue(row.Year - 1, out var prevGdp) && prevGdp.RealGdp is > 0)
                gdpGrowth = (row.RealGdp.Value - prevGdp.RealGdp.Value) / prevGdp.RealGdp.Value;

            growths.Add((row, liquidityGrowth, gdpGrowth));
        }

        static decimal Avg(IEnumerable<decimal> values)
        {
            var list = values.ToList();
            return list.Count > 0 ? list.Average() : 0m;
        }

        // میانگین‌ها مثل فایل روی سال‌های بعد از ۱۳۷۱ (از ۱۳۷۲) حساب می‌شوند
        var moneyGrowthAvg = Avg(growths
            .Where(g => g.Row.Year > InflationModelParams.BaseYear && g.LiquidityGrowth is not null)
            .Select(g => g.LiquidityGrowth!.Value));
        var gdpGrowthAvg = Avg(growths
            .Where(g => g.Row.Year > InflationModelParams.BaseYear && g.GdpGrowth is not null)
            .Select(g => g.GdpGrowth!.Value));

        var priceGrowth = moneyGrowthAvg - gdpGrowthAvg;
        var dollarInflation = InflationModelParams.DollarInflation;
        var netInflation = priceGrowth - dollarInflation;

        var latestYear = rows.Count > 0 ? rows[^1].Year : InflationModelParams.BaseYear;
        var yearsSpan = Math.Max(0, latestYear - InflationModelParams.BaseYear);
        var netFactor = 1m + netInflation;
        var multiplier = yearsSpan == 0 ? 1m : (decimal)Math.Pow((double)netFactor, yearsSpan);

        var views = growths.Select(g =>
        {
            decimal? modelFx = g.Row.Year < InflationModelParams.BaseYear
                ? null
                : InflationModelParams.BaseFxRate *
                  (decimal)Math.Pow((double)netFactor, g.Row.Year - InflationModelParams.BaseYear);
            return new InflationYearView(g.Row, g.LiquidityGrowth, g.GdpGrowth, modelFx);
        }).ToList();

        return new InflationModelResult
        {
            Rows = views,
            LatestYear = latestYear,
            YearsSpan = yearsSpan,
            MoneyGrowthAvg = moneyGrowthAvg,
            GdpGrowthAvg = gdpGrowthAvg,
            PriceGrowth = priceGrowth,
            DollarInflation = dollarInflation,
            NetInflation = netInflation,
            Multiplier = multiplier,
            ModelFx = InflationModelParams.BaseFxRate * multiplier
        };
    }

    public async Task<InflationYearFormModel?> GetFormAsync(int? id)
    {
        if (id is > 0)
        {
            var row = await _uow.InflationYears.GetByIdAsync(id.Value)
                ?? throw new BusinessRuleException("ردیف موردنظر پیدا نشد.");
            return new InflationYearFormModel
            {
                Id = row.Id,
                Year = row.Year,
                Liquidity = row.Liquidity,
                RealGdp = row.RealGdp,
                GdpGrowthPercent = row.RealGdpGrowth is null ? null : Math.Round(row.RealGdpGrowth.Value * 100m, 4),
                MarketFx = row.MarketFx,
                IsEstimate = row.IsEstimate
            };
        }

        var rows = await _uow.InflationYears.GetAllAsync();
        return new InflationYearFormModel
        {
            Year = rows.Count > 0 ? rows[^1].Year + 1 : FaDigits.TodayJalali().Year
        };
    }

    public async Task SaveAsync(InflationYearFormModel form)
    {
        if (form.Year is < 1300 or > 1500)
            throw new BusinessRuleException("سال باید بین ۱۳۰۰ تا ۱۵۰۰ باشد.");

        var duplicate = await _uow.InflationYears.FindByYearAsync(form.Year, form.Id == 0 ? null : form.Id);
        if (duplicate is not null)
            throw new BusinessRuleException("برای این سال قبلاً ردیف ثبت شده است.");

        decimal liquidity;
        var isEstimate = form.IsEstimate;
        if (form.MidYearEstimate)
        {
            if (form.MidYearLiquidity is null or <= 0)
                throw new BusinessRuleException("نقدینگی تا ماه موردنظر را وارد کنید.");
            if (form.MidYearMonth is null or < 1 or > 11)
                throw new BusinessRuleException("شمارهٔ ماه باید بین ۱ تا ۱۱ باشد.");

            var prev = await _uow.InflationYears.FindByYearAsync(form.Year - 1);
            if (prev is null)
                throw new BusinessRuleException("برای برآورد میان‌سال، ابتدا دادهٔ سال قبل را ثبت کنید.");

            // روش فایل: افزایش دورهٔ سپری‌شده ÷ ماه × ماه‌های باقی‌مانده
            var monthlyIncrease = (form.MidYearLiquidity.Value - prev.Liquidity) / form.MidYearMonth.Value;
            liquidity = form.MidYearLiquidity.Value + monthlyIncrease * (12 - form.MidYearMonth.Value);
            isEstimate = true;
        }
        else
        {
            if (form.Liquidity is null or <= 0)
                throw new BusinessRuleException("نقدینگی پایان سال را وارد کنید.");
            liquidity = form.Liquidity.Value;
        }

        if (form.RealGdp is null && form.GdpGrowthPercent is null)
            throw new BusinessRuleException("سطح تولید ناخالص واقعی یا نرخ رشد آن را وارد کنید.");

        if (form.RealGdp is not null && form.RealGdp <= 0)
            throw new BusinessRuleException("سطح تولید ناخالص واقعی باید بزرگ‌تر از صفر باشد.");

        var entity = form.Id == 0 ? new InflationYear() : await _uow.InflationYears.GetByIdAsync(form.Id)
            ?? throw new BusinessRuleException("ردیف موردنظر پیدا نشد.");

        entity.Year = form.Year;
        entity.Liquidity = Math.Round(liquidity, 4);
        entity.RealGdp = form.RealGdp is null ? null : Math.Round(form.RealGdp.Value, 2);
        entity.RealGdpGrowth = form.GdpGrowthPercent is null
            ? null
            : Math.Round(form.GdpGrowthPercent.Value / 100m, 9);
        entity.MarketFx = form.MarketFx is null ? null : Math.Round(form.MarketFx.Value, 2);
        entity.IsEstimate = isEstimate;

        if (form.Id == 0)
            await _uow.InflationYears.AddAsync(entity);

        await _uow.CompleteAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var row = await _uow.InflationYears.GetByIdAsync(id)
            ?? throw new BusinessRuleException("ردیف موردنظر پیدا نشد.");
        await _uow.InflationYears.DeleteAsync(row);
        await _uow.CompleteAsync();
    }
}

/// <summary>قالب‌بندی اعداد فارسی برای خروجی‌های مدل.</summary>
public static class InflationFormat
{
    private static readonly CultureInfo Cn = CultureInfo.InvariantCulture;

    /// <summary>عدد با جداکنندهٔ هزارگان و اعشار فارسی.</summary>
    public static string Number(decimal? value, string format = "#,0.##") =>
        value is null
            ? "—"
            : FaDigits.Digits(value.Value.ToString(format, Cn)).Replace('.', '٫').Replace(',', '٬');

    /// <summary>کسر به درصد فارسی (۰٫۲۸۳۵ ← ۲۸٫۳۵٪).</summary>
    public static string Percent(decimal? fraction) =>
        fraction is null
            ? "—"
            : FaDigits.Digits((fraction.Value * 100m).ToString("0.##", Cn)).Replace('.', '٫') + "٪";
}
