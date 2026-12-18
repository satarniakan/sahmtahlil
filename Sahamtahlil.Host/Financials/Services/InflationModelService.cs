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

    /// <summary>سال شروع دورهٔ تحریمی؛ نسبت رشد دلار به پول قبل و بعد از این سال جداگینه.</summary>
    public const int SanctionYear = 1397;

    /// <summary>رشدهای فرضی نقدینگی سال بعد در جدول سناریو (کسر).</summary>
    public static readonly decimal[] ScenarioMoneyGrowths = [0.20m, 0.25m, 0.30m, 0.35m, 0.40m];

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
    decimal? ModelFx,
    decimal? DollarGrowth,
    decimal? DollarToLiquidityRatio,
    decimal? BubblePercent,
    decimal? Multiplier)
{
    public int Year => Row.Year;
    public decimal Liquidity => Row.Liquidity;
    public decimal? RealGdp => Row.RealGdp;
    public decimal? MarketFx => Row.MarketFx;
    public decimal? Money => Row.Money;
    public decimal? QuasiMoney => Row.QuasiMoney;
    public decimal? BaseMoney => Row.BaseMoney;
    public bool IsEstimate => Row.IsEstimate;
}

/// <summary>
/// روش دوم کلاس: نسبت «متوسط رشد دلار» به «متوسط رشد نقدینگی» روی سال‌های یک دوره.
/// نسبت از نسبتِ میانگین‌ها گرفته می‌شود نه میانگینِ نسبت‌ها، تا سال‌هایی با رشد نقدینگی نزدیک صفر
/// عدد را نپراند.
/// </summary>
public sealed record DollarLiquidityRatioView(bool IsSanctionPeriod, int YearCount, decimal? DollarGrowthAvg, decimal? MoneyGrowthAvg)
{
    public decimal? Ratio => DollarGrowthAvg is not null && MoneyGrowthAvg is > 0
        ? DollarGrowthAvg / MoneyGrowthAvg
        : null;
}

/// <summary>یک سطر جدول سناریو: نرخ ارز پایان سال بعد برای یک رشد فرضی نقدینگی.</summary>
public sealed record FxScenarioRow(decimal MoneyGrowth, decimal Inflation, decimal NetInflation, decimal PppFx, decimal? LiquidityRatioFx);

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

    /// <summary>سال بعد از آخرین سال دارای داده.</summary>
    public int NextYear { get; init; }
    /// <summary>
    /// پیش‌بینی نرخ ارز پایان سال بعد با قاعدهٔ کلاس: خالص تورم روی نرخ مدل سال آخر اعمال می‌شود،
    /// نه روی نرخ بازار.
    /// </summary>
    public decimal NextYearFx { get; init; }
    /// <summary>فاصلهٔ نرخ بازار از نرخ مدل در آخرین سال (کسر؛ مثبت = حباب).</summary>
    public decimal? LatestBubble { get; init; }
    public required IReadOnlyList<DollarLiquidityRatioView> LiquidityRatios { get; init; }
    /// <summary>نسبت دوره‌ای که سال آخر داده در آن می‌افتد؛ مبنای پیش‌بینی روش دوم.</summary>
    public DollarLiquidityRatioView? LatestPeriodRatio { get; init; }
    /// <summary>
    /// پیش‌بینی روش دوم: نرخ بازار سال آخر × (۱ + متوسط رشد نقدینگی × نسبت دورهٔ اخیر)؛
    /// بدون نرخ بازار یا بدون نسبت null.
    /// </summary>
    public decimal? LiquidityRatioFx { get; init; }
    public required IReadOnlyList<FxScenarioRow> Scenarios { get; init; }
    /// <summary>ضریب فزایندهٔ آخرین سال (نقدینگی ÷ پایهٔ پولی)؛ بدون پایهٔ پولی null.</summary>
    public decimal? LatestMultiplier { get; init; }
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

    public decimal? Money { get; set; }
    public decimal? QuasiMoney { get; set; }
    public decimal? BaseMoney { get; set; }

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

        static decimal? Growth(decimal? current, decimal? previous) =>
            current is not null && previous is > 0 ? (current.Value - previous.Value) / previous.Value : null;

        var growths = new List<(InflationYear Row, decimal? LiquidityGrowth, decimal? GdpGrowth, decimal? DollarGrowth)>();
        foreach (var row in rows)
        {
            byYear.TryGetValue(row.Year - 1, out var prev);

            var gdpGrowth = row.RealGdpGrowth;
            if (gdpGrowth is null && row.RealGdp is not null && prev?.RealGdp is > 0)
                gdpGrowth = (row.RealGdp.Value - prev.RealGdp.Value) / prev.RealGdp.Value;

            growths.Add((row, Growth(row.Liquidity, prev?.Liquidity), gdpGrowth, Growth(row.MarketFx, prev?.MarketFx)));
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
            var liquidityGrowth = g.LiquidityGrowth;
            var dollarGrowth = g.DollarGrowth;
            decimal? modelFx = g.Row.Year < InflationModelParams.BaseYear
                ? null
                : InflationModelParams.BaseFxRate *
                  (decimal)Math.Pow((double)netFactor, g.Row.Year - InflationModelParams.BaseYear);
            return new InflationYearView(
                g.Row, liquidityGrowth, g.GdpGrowth, modelFx,
                dollarGrowth,
                dollarGrowth is not null && liquidityGrowth is > 0 ? dollarGrowth / liquidityGrowth : null,
                g.Row.MarketFx is not null && modelFx is > 0 ? (g.Row.MarketFx.Value - modelFx.Value) / modelFx.Value : null,
                g.Row.BaseMoney is > 0 ? g.Row.Liquidity / g.Row.BaseMoney.Value : null);
        }).ToList();

        DollarLiquidityRatioView RatioFor(bool sanctionPeriod)
        {
            var years = views
                .Where(v => v.Year > InflationModelParams.BaseYear
                            && (v.Year >= InflationModelParams.SanctionYear) == sanctionPeriod
                            && v.DollarGrowth is not null && v.LiquidityGrowth is not null)
                .ToList();
            return new DollarLiquidityRatioView(
                sanctionPeriod,
                years.Count,
                years.Count > 0 ? years.Average(v => v.DollarGrowth!.Value) : null,
                years.Count > 0 ? years.Average(v => v.LiquidityGrowth!.Value) : null);
        }

        var liquidityRatios = new List<DollarLiquidityRatioView> { RatioFor(false), RatioFor(true) };
        var latestPeriodRatio = liquidityRatios[latestYear >= InflationModelParams.SanctionYear ? 1 : 0];
        var latestMarketFx = rows.Count > 0 ? rows[^1].MarketFx : null;
        var periodRatio = latestPeriodRatio.Ratio;
        var latestModelFx = InflationModelParams.BaseFxRate * multiplier;
        var scenarios = InflationModelParams.ScenarioMoneyGrowths
            .Select(m =>
            {
                var inflation = m - gdpGrowthAvg;
                return new FxScenarioRow(
                    m,
                    inflation,
                    inflation - dollarInflation,
                    latestModelFx * (1m + inflation - dollarInflation),
                    latestMarketFx is not null && periodRatio is not null
                        ? latestMarketFx.Value * (1m + m * periodRatio.Value)
                        : null);
            })
            .ToList();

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
            ModelFx = latestModelFx,
            NextYear = latestYear + 1,
            NextYearFx = latestModelFx * netFactor,
            LatestBubble = views.Count > 0 ? views[^1].BubblePercent : null,
            LiquidityRatios = liquidityRatios,
            LatestPeriodRatio = latestPeriodRatio,
            LiquidityRatioFx = latestMarketFx is not null && periodRatio is not null
                ? latestMarketFx.Value * (1m + moneyGrowthAvg * periodRatio.Value)
                : null,
            Scenarios = scenarios,
            LatestMultiplier = views.Count > 0 ? views[^1].Multiplier : null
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
                Money = row.Money,
                QuasiMoney = row.QuasiMoney,
                BaseMoney = row.BaseMoney,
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

        if (form.Money is <= 0 || form.QuasiMoney is <= 0 || form.BaseMoney is <= 0)
            throw new BusinessRuleException("پول، شبه‌پول و پایهٔ پولی باید بزرگ‌تر از صفر باشند.");

        var entity = form.Id == 0 ? new InflationYear() : await _uow.InflationYears.GetByIdAsync(form.Id)
            ?? throw new BusinessRuleException("ردیف موردنظر پیدا نشد.");

        entity.Year = form.Year;
        entity.Liquidity = Math.Round(liquidity, 4);
        entity.RealGdp = form.RealGdp is null ? null : Math.Round(form.RealGdp.Value, 2);
        entity.RealGdpGrowth = form.GdpGrowthPercent is null
            ? null
            : Math.Round(form.GdpGrowthPercent.Value / 100m, 9);
        entity.MarketFx = form.MarketFx is null ? null : Math.Round(form.MarketFx.Value, 2);
        entity.Money = form.Money is null ? null : Math.Round(form.Money.Value, 4);
        entity.QuasiMoney = form.QuasiMoney is null ? null : Math.Round(form.QuasiMoney.Value, 4);
        entity.BaseMoney = form.BaseMoney is null ? null : Math.Round(form.BaseMoney.Value, 4);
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
