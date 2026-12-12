using Sahamtahlil.Domain.Exceptions;
using Sahamtahlil.Host.Financials.Data;
using Sahamtahlil.Host.Financials.Entities;

namespace Sahamtahlil.Host.Financials.Services;

public sealed class ActivityAnalysisResult
{
    public string CompanyName { get; init; } = "";
    public string PeriodLabel { get; init; } = "";
    public decimal TotalSales { get; init; }
    public List<AnalysisMetricRow> Metrics { get; init; } = new();
    public List<AnalysisRule> Rules { get; init; } = new();
    public List<string> Notes { get; init; } = new();
}

/// <summary>
/// تحلیل گزارش فعالیت ماهانه: روند فروش ماه‌به‌ماه و سال‌به‌سال، تمرکز محصولات و پیش‌بینی ماه بعد.
/// این تحلیل عمداً از قواعد صورت‌های مالی جدا است؛ بدهی و حاشیه سود اینجا معنا ندارد.
/// </summary>
public sealed class ActivityAnalysisService
{
    private readonly IFinancialsUnitOfWork _uow;

    public ActivityAnalysisService(IFinancialsUnitOfWork uow) => _uow = uow;

    public async Task<ActivityAnalysisResult> AnalyzeAsync(int companyId, int activityId)
    {
        var company = await _uow.Companies.GetByIdAsync(companyId)
            ?? throw new BusinessRuleException("شرکت موردنظر پیدا نشد.");

        var current = await _uow.Activities.GetWithLinesAsync(activityId)
            ?? throw new BusinessRuleException("گزارش فعالیت موردنظر پیدا نشد.");

        var activities = await _uow.Activities.GetByCompanyAsync(companyId);
        var lines = await _uow.Activities.GetLinesAsync(activities.Select(a => a.Id).ToList());

        List<ActivityLine> LinesOf(int id) => lines.Where(l => l.PeriodActivityId == id).ToList();
        static decimal Total(IEnumerable<ActivityLine> set) => set.Sum(l => l.SalesAmount ?? 0);

        static Dictionary<(string Section, string Product), decimal> ByProduct(IEnumerable<ActivityLine> set) =>
            set.GroupBy(l => (l.Section ?? "", l.ProductName))
               .ToDictionary(g => g.Key, g => g.Sum(l => l.SalesAmount ?? 0));

        var currentLines = LinesOf(current.Id);
        var currentTotal = Total(currentLines);

        var (prevYear, prevMonth) = current.PeriodMonth == 1
            ? (current.PeriodYear - 1, 12)
            : (current.PeriodYear, current.PeriodMonth - 1);
        var previous = activities.FirstOrDefault(a =>
            a.Id != current.Id && a.PeriodYear == prevYear && a.PeriodMonth == prevMonth);
        var previousLines = previous is null ? new List<ActivityLine>() : LinesOf(previous.Id);
        var previousTotal = Total(previousLines);
        var previousByProduct = ByProduct(previousLines);

        var lastYearSameMonth = activities.FirstOrDefault(a =>
            a.Id != current.Id && a.PeriodYear == current.PeriodYear - 1 && a.PeriodMonth == current.PeriodMonth);
        var lastYearTotal = lastYearSameMonth is null ? (decimal?)null : Total(LinesOf(lastYearSameMonth.Id));

        var currentByProduct = ByProduct(currentLines);
        var topProduct = currentByProduct.OrderByDescending(kv => kv.Value).FirstOrDefault();
        var topShare = currentTotal > 0 ? Math.Round(topProduct.Value / currentTotal * 100, 1) : (decimal?)null;

        var forecast = ForecastNextMonth(activities, lines, current);

        decimal? Change(decimal? cur, decimal? prev) =>
            cur is not null && prev is not null && prev.Value != 0
                ? Math.Round((cur.Value - prev.Value) / Math.Abs(prev.Value) * 100, 1)
                : null;

        var metrics = new List<AnalysisMetricRow>
        {
            new()
            {
                Title = "فروش ماه (میلیون ریال)",
                Current = currentTotal,
                Previous = previous is null ? null : previousTotal,
                ChangePercent = Change(currentTotal, previous is null ? null : previousTotal),
                Forecast = forecast
            },
            new()
            {
                Title = "تعداد اقلام فروش",
                Current = currentByProduct.Count,
                Previous = previous is null ? null : previousByProduct.Count,
                ChangePercent = null
            },
            new()
            {
                Title = "سهم بزرگ‌ترین محصول",
                Current = topShare,
                Previous = null,
                ChangePercent = null,
                IsPercent = true
            }
        };

        var rules = new List<AnalysisRule>
        {
            new()
            {
                Title = "پیوستگی گزارش ماهانه",
                Status = previous is null ? RuleStatus.Watch : RuleStatus.Good,
                Value = previous is null ? "—" : FaDigits.Digits($"{prevYear}/{prevMonth:00}"),
                Source = "وجود گزارش فعالیت ماه قبل در سامانه",
                Message = previous is null
                    ? "گزارش ماه قبل ثبت نشده است؛ برای مقایسهٔ ماه‌به‌ماه آن را هم وارد کنید."
                    : "گزارش ماه قبل موجود است و مقایسهٔ ماه‌به‌ماه انجام شد."
            }
        };

        var mom = Change(currentTotal, previousTotal);
        rules.Add(new AnalysisRule
        {
            Title = "رشد فروش ماه‌به‌ماه",
            Status = mom is null ? RuleStatus.Info : mom >= 0 ? RuleStatus.Good : mom >= -20 ? RuleStatus.Watch : RuleStatus.Bad,
            Value = mom is null ? "—" : $"{mom.Value:N1}٪",
            Source = previous is null
                ? "برای مقایسه، گزارش ماه قبل لازم است"
                : $"فروش این ماه {Money(currentTotal)} ÷ فروش ماه قبل {Money(previousTotal)}",
            Message = mom switch
            {
                null => "مقایسهٔ ماه‌به‌ماه ممکن نیست.",
                >= 0 => "فروش نسبت به ماه قبل رشد کرده است.",
                >= -20 => "کاهش ملایم فروش نسبت به ماه قبل.",
                _ => "افت شدید فروش نسبت به ماه قبل؛ علت را بررسی کنید."
            }
        });

        var yoy = Change(currentTotal, lastYearTotal);
        rules.Add(new AnalysisRule
        {
            Title = "رشد فروش سال‌به‌سال (ماه مشابه)",
            Status = yoy is null ? RuleStatus.Info : yoy >= 0 ? RuleStatus.Good : yoy >= -20 ? RuleStatus.Watch : RuleStatus.Bad,
            Value = yoy is null ? "—" : $"{yoy.Value:N1}٪",
            Source = lastYearTotal is null
                ? "گزارش همین ماه از سال قبل لازم است"
                : $"فروش این ماه {Money(currentTotal)} ÷ فروش ماه مشابه سال قبل {Money(lastYearTotal.Value)}",
            Message = yoy switch
            {
                null => "برای مقایسهٔ سال‌به‌سال، گزارش همین ماه از سال قبل لازم است.",
                >= 0 => "فروش نسبت به ماه مشابه سال قبل افزایش یافته است.",
                >= -20 => "کاهش ملایم فروش نسبت به سال قبل.",
                _ => "افت شدید فروش نسبت به ماه مشابه سال قبل."
            }
        });

        rules.Add(new AnalysisRule
        {
            Title = "تمرکز فروش",
            Status = topShare is null ? RuleStatus.Info : topShare > 60 ? RuleStatus.Watch : RuleStatus.Good,
            Value = topShare is null ? "—" : $"{topShare.Value:N1}٪",
            Source = topShare is null
                ? "برای محاسبه، مبلغ فروش اقلام لازم است"
                : $"فروش «{topProduct.Key.Product}» {Money(topProduct.Value)} ÷ جمع فروش {Money(currentTotal)}",
            Message = topShare switch
            {
                null => "مبلغ فروشی ثبت نشده است.",
                > 60 => "بیش از نیمی از فروش به یک محصول وابسته است؛ ریسک تمرکز دارد.",
                _ => "ترکیب فروش متنوع است."
            }
        });

        var dropRule = BuildDropRule(currentByProduct, previousByProduct, previousTotal);
        rules.Add(dropRule);

        var notes = new List<string>
        {
            "مبالغ فروش به میلیون ریال است؛ مقدار تولید و فروش هر قلم با واحد خودش در گزارش ذخیره می‌شود."
        };
        if (previous is null)
            notes.Add("این اولین گزارش ثبت‌شدهٔ فعالیت برای این شرکت است؛ روند و پیش‌بینی کامل نمی‌شود.");
        if (forecast is not null)
            notes.Add("پیش‌بینی فروش ماه بعد با روند خطی چند ماه اخیر (حداقل ۲ نقطه) محاسبه شده است.");
        else if (previous is null)
            notes.Add("برای پیش‌بینی، حداقل دو ماه گزارش فعالیت لازم است.");

        return new ActivityAnalysisResult
        {
            CompanyName = company.Name,
            PeriodLabel = FaDigits.PeriodLabel(PeriodType.Monthly, current.PeriodYear, current.PeriodMonth),
            TotalSales = currentTotal,
            Metrics = metrics,
            Rules = rules,
            Notes = notes
        };
    }

    private static AnalysisRule BuildDropRule(
        Dictionary<(string Section, string Product), decimal> currentByProduct,
        Dictionary<(string Section, string Product), decimal> previousByProduct,
        decimal previousTotal)
    {
        if (previousByProduct.Count == 0 || previousTotal <= 0)
            return new AnalysisRule
            {
                Title = "بزرگ‌ترین افت محصول",
                Status = RuleStatus.Info,
                Value = "—",
                Source = "برای مقایسهٔ محصول‌به‌محصول، گزارش ماه قبل لازم است",
                Message = "گزارش ماه قبل برای بررسی افت محصول‌ها موجود نیست."
            };

        var worst = previousByProduct
            .Where(kv => kv.Value >= previousTotal * 0.05m)
            .Select(kv =>
            {
                currentByProduct.TryGetValue(kv.Key, out var cur);
                var drop = (kv.Value - cur) / kv.Value * 100;
                return (kv.Key, Previous: kv.Value, Current: cur, Drop: drop);
            })
            .OrderByDescending(x => x.Drop)
            .FirstOrDefault();

        if (worst.Key.Product is null || worst.Drop < 50)
            return new AnalysisRule
            {
                Title = "بزرگ‌ترین افت محصول",
                Status = RuleStatus.Good,
                Value = worst.Key.Product is null ? "—" : $"{worst.Drop:N1}٪",
                Source = "مقایسهٔ فروش هر محصول با ماه قبل",
                Message = "افت شدید (بیش از ۵۰٪) در هیچ محصول مهمی دیده نشد."
            };

        return new AnalysisRule
        {
            Title = "بزرگ‌ترین افت محصول",
            Status = RuleStatus.Watch,
            Value = $"{worst.Drop:N1}٪",
            Source = $"فروش «{worst.Key.Product}»: {Money(worst.Previous)} ← {Money(worst.Current)}",
            Message = "فروش این محصول نسبت به ماه قبل بیش از نیمی کاهش یافته است؛ بررسی شود."
        };
    }

    private static decimal? ForecastNextMonth(List<PeriodActivity> activities, List<ActivityLine> lines, PeriodActivity current)
    {
        var history = activities
            .Where(a => a.PeriodYear < current.PeriodYear ||
                        (a.PeriodYear == current.PeriodYear && a.PeriodMonth <= current.PeriodMonth))
            .OrderBy(a => a.PeriodYear)
            .ThenBy(a => a.PeriodMonth)
            .TakeLast(4)
            .Select(a => (a, Total: lines.Where(l => l.PeriodActivityId == a.Id).Sum(l => l.SalesAmount ?? 0)))
            .ToList();

        if (history.Count < 2)
            return null;

        // رگرسیون خطی ساده روی ترتیب ماه‌های موجود؛ نتیجه پیش‌بینی ماه بعد است.
        var xs = Enumerable.Range(0, history.Count).Select(i => (decimal)i).ToList();
        var ys = history.Select(h => h.Total).ToList();

        var n = xs.Count;
        var sumX = xs.Sum();
        var sumY = ys.Sum();
        var sumXY = xs.Zip(ys, (x, y) => x * y).Sum();
        var sumXX = xs.Sum(x => x * x);
        var denominator = n * sumXX - sumX * sumX;
        if (denominator == 0)
            return null;

        var slope = (n * sumXY - sumX * sumY) / denominator;
        var intercept = (sumY - slope * sumX) / n;
        var next = intercept + slope * history.Count;
        return Math.Max(0, Math.Round(next, 0));
    }

    private static string Money(decimal value) => value.ToString("N0");
}
