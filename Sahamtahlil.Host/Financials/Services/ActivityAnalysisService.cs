using Sahamtahlil.Domain.Exceptions;
using Sahamtahlil.Host.Financials.Data;
using Sahamtahlil.Host.Financials.Entities;

namespace Sahamtahlil.Host.Financials.Services;

public sealed class ActivityAnalysisResult
{
    public string CompanyName { get; init; } = "";
    public string PeriodLabel { get; init; } = "";
    public int MonthsCount { get; init; }
    public decimal TotalSales { get; init; }
    public List<AnalysisMetricRow> Metrics { get; init; } = new();
    public List<AnalysisRule> Rules { get; init; } = new();
    public List<string> Notes { get; init; } = new();
    public List<ActivitySeriesMonth> SeriesMonths { get; init; } = new();
    public List<ActivitySeriesProduct> SeriesProducts { get; init; } = new();
}

public sealed class ActivitySeriesMonth
{
    public int Year { get; init; }
    public int Month { get; init; }
    public string Label { get; init; } = "";
    public decimal TotalSales { get; init; }
}

public sealed class ActivitySeriesProduct
{
    public string Name { get; init; } = "";
    public List<decimal> Values { get; init; } = new();
}

/// <summary>
/// تحلیل گزارش فعالیت ماهانه: روند فروش دوره، جهت و افت‌های ماه‌به‌ماه، تمرکز محصولات و پیش‌بینی ماه بعد.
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

        _ = await _uow.Activities.GetWithLinesAsync(activityId)
            ?? throw new BusinessRuleException("گزارش فعالیت موردنظر پیدا نشد.");

        var activities = await _uow.Activities.GetByCompanyAsync(companyId);
        var lines = await _uow.Activities.GetLinesAsync(activities.Select(a => a.Id).ToList());

        List<ActivityLine> LinesOf(int id) => lines.Where(l => l.PeriodActivityId == id).ToList();
        static decimal Total(IEnumerable<ActivityLine> set) => set.Sum(l => l.SalesAmount ?? 0);
        static Dictionary<(string Section, string Product), decimal> ByProduct(IEnumerable<ActivityLine> set) =>
            set.GroupBy(l => (l.Section ?? "", l.ProductName))
               .ToDictionary(g => g.Key, g => g.Sum(l => l.SalesAmount ?? 0));

        var ordered = activities.OrderBy(a => a.PeriodYear).ThenBy(a => a.PeriodMonth).ToList();
        var monthLines = ordered.ToDictionary(a => a.Id, a => LinesOf(a.Id));
        var monthTotals = ordered.Select(a => Total(monthLines[a.Id])).ToList();
        var monthLabels = ordered.Select(a => MonthLabel(a.PeriodYear, a.PeriodMonth)).ToList();

        var monthsCount = ordered.Count;
        var hasTrend = monthsCount >= 2;
        var periodTotal = monthTotals.Sum();
        var firstTotal = monthTotals[0];
        var lastTotal = monthTotals[^1];

        var firstByProduct = ByProduct(monthLines[ordered[0].Id]);
        var lastByProduct = ByProduct(monthLines[ordered[^1].Id]);
        var periodByProduct = ByProduct(ordered.SelectMany(a => monthLines[a.Id]));
        var topProduct = periodByProduct.OrderByDescending(kv => kv.Value).FirstOrDefault();
        var topShare = periodTotal > 0 && periodByProduct.Count > 0
            ? Math.Round(periodByProduct.Values.Max() / periodTotal * 100, 1)
            : (decimal?)null;

        decimal? Change(decimal? cur, decimal? prev) =>
            cur is not null && prev is not null && prev.Value != 0
                ? Math.Round((cur.Value - prev.Value) / Math.Abs(prev.Value) * 100, 1)
                : null;

        decimal? TopShareOf(Dictionary<(string Section, string Product), decimal> byProduct, decimal total) =>
            total > 0 && byProduct.Count > 0
                ? Math.Round(byProduct.Values.Max() / total * 100, 1)
                : null;

        var firstShare = TopShareOf(firstByProduct, firstTotal);
        var lastShare = TopShareOf(lastByProduct, lastTotal);

        var forecast = ForecastNextMonth(ordered, monthLines);

        var metrics = new List<AnalysisMetricRow>
        {
            new()
            {
                Title = "فروش ماهانه (میلیون ریال)",
                Current = lastTotal,
                Previous = hasTrend ? firstTotal : null,
                ChangePercent = hasTrend ? Change(lastTotal, firstTotal) : null,
                Forecast = forecast
            },
            new()
            {
                Title = "تعداد اقلام فروش",
                Current = lastByProduct.Count,
                Previous = hasTrend ? firstByProduct.Count : null,
                ChangePercent = null
            },
            new()
            {
                Title = "سهم بزرگ‌ترین محصول",
                Current = lastShare,
                Previous = hasTrend ? firstShare : null,
                ChangePercent = null,
                IsPercent = true
            }
        };

        var rules = new List<AnalysisRule>();

        if (!hasTrend)
        {
            rules.Add(new AnalysisRule
            {
                Title = "پیوستگی گزارش‌های دوره",
                Status = RuleStatus.Watch,
                Value = $"{FaDigits.Digits(monthsCount.ToString())} ماه",
                Source = "فقط یک گزارش فعالیت ثبت شده است",
                Message = "برای تحلیل روند حداقل دو ماه گزارش فعالیت لازم است."
            });
        }
        else
        {
            var missing = new List<string>();
            for (var i = 1; i < ordered.Count; i++)
            {
                var (year, month) = NextMonth(ordered[i - 1].PeriodYear, ordered[i - 1].PeriodMonth);
                while (year * 12 + month < ordered[i].PeriodYear * 12 + ordered[i].PeriodMonth)
                {
                    missing.Add(MonthLabel(year, month));
                    (year, month) = NextMonth(year, month);
                }
            }

            rules.Add(new AnalysisRule
            {
                Title = "پیوستگی گزارش‌های دوره",
                Status = missing.Count == 0 ? RuleStatus.Good : RuleStatus.Watch,
                Value = $"{FaDigits.Digits(monthsCount.ToString())} ماه",
                Source = missing.Count == 0
                    ? $"از {monthLabels[0]} تا {monthLabels[^1]} بدون وقفه"
                    : $"ماه‌های ثبت‌نشده بین گزارش‌ها: {string.Join("، ", missing)}",
                Message = missing.Count == 0
                    ? "همهٔ ماه‌های بازهٔ ثبت‌شده پیوسته‌اند و مقایسهٔ ماه‌به‌ماه کامل است."
                    : "بین گزارش‌ها وقفه هست؛ ماه‌های غایب در روند و مقایسه‌ها جای خالی می‌گذارند."
            });

            var trend = Change(lastTotal, firstTotal);
            rules.Add(new AnalysisRule
            {
                Title = "روند کلی فروش دوره",
                Status = trend is null ? RuleStatus.Info : trend >= 0 ? RuleStatus.Good : trend >= -20 ? RuleStatus.Watch : RuleStatus.Bad,
                Value = trend is null ? "—" : $"{trend.Value:N1}٪",
                Source = trend is null
                    ? "فروش ماه اول دوره صفر است و درصد تغییر تعریف نمی‌شود"
                    : $"فروش {monthLabels[0]} {Money(firstTotal)} ← فروش {monthLabels[^1]} {Money(lastTotal)}",
                Message = trend switch
                {
                    null => "نمی‌توان درصد تغییر کل دوره را محاسبه کرد.",
                    >= 0 => "فروش از ابتدای دوره تا پایان آن رشد کرده است.",
                    >= -20 => "فروش از ابتدای دوره تا پایان آن کاهش ملایم داشته است.",
                    _ => "فروش از ابتدای دوره تا پایان آن افت شدید داشته است."
                }
            });

            var ups = 0;
            var downs = 0;
            var flats = 0;
            for (var i = 1; i < monthsCount; i++)
            {
                if (monthTotals[i] > monthTotals[i - 1])
                    ups++;
                else if (monthTotals[i] < monthTotals[i - 1])
                    downs++;
                else
                    flats++;
            }

            rules.Add(new AnalysisRule
            {
                Title = "جهت روند ماه‌به‌ماه",
                Status = ups > downs ? RuleStatus.Good : downs > ups ? RuleStatus.Watch : RuleStatus.Info,
                Value = $"{FaDigits.Digits(ups.ToString())}↑ / {FaDigits.Digits(downs.ToString())}↓",
                Source = $"مقایسهٔ فروش هر ماه با ماه قبل‌تر در {FaDigits.Digits((monthsCount - 1).ToString())} مسیر"
                         + (flats > 0 ? $" ({FaDigits.Digits(flats.ToString())} ماه بدون تغییر)" : ""),
                Message = ups > downs
                    ? "روند غالب صعودی است؛ فروش در بیشتر مسیرها افزایش یافته است."
                    : downs > ups
                        ? "روند غالب نزولی است؛ فروش در بیشتر مسیرها کاهش یافته است."
                        : "روند خنثی است؛ تعداد مسیرهای افزایش و کاهش برابر است."
            });

            (int Index, decimal Prev, decimal Cur, decimal Drop)? worstDrop = null;
            for (var i = 1; i < monthsCount; i++)
            {
                if (monthTotals[i - 1] <= 0 || monthTotals[i] >= monthTotals[i - 1])
                    continue;

                var drop = Math.Round((monthTotals[i - 1] - monthTotals[i]) / monthTotals[i - 1] * 100, 1);
                if (worstDrop is null || drop > worstDrop.Value.Drop)
                    worstDrop = (i, monthTotals[i - 1], monthTotals[i], drop);
            }

            if (worstDrop is null)
            {
                rules.Add(new AnalysisRule
                {
                    Title = "بیشترین افت ماه‌به‌ماه",
                    Status = RuleStatus.Good,
                    Value = "—",
                    Source = "مقایسهٔ فروش هر ماه با ماه قبل‌تر در کل دوره",
                    Message = "در هیچ مسیری افت ماه‌به‌ماه دیده نشد."
                });
            }
            else
            {
                var w = worstDrop.Value;
                rules.Add(new AnalysisRule
                {
                    Title = "بیشترین افت ماه‌به‌ماه",
                    Status = w.Drop <= 20 ? RuleStatus.Good : w.Drop <= 50 ? RuleStatus.Watch : RuleStatus.Bad,
                    Value = $"{w.Drop:N1}٪",
                    Source = $"فروش {monthLabels[w.Index - 1]} {Money(w.Prev)} ← {monthLabels[w.Index]} {Money(w.Cur)}",
                    Message = w.Drop <= 20
                        ? "بزرگ‌ترین افت ماه‌به‌ماه ملایم است."
                        : w.Drop <= 50
                            ? "در یکی از مسیرها افت محسوس ماه‌به‌ماه دیده می‌شود؛ بررسی شود."
                            : "در یکی از مسیرها افت شدید ماه‌به‌ماه دیده می‌شود؛ علت را بررسی کنید."
                });
            }
        }

        (int Index, string Product, decimal Prev, decimal Cur, decimal Drop)? worstProduct = null;
        if (hasTrend)
        {
            for (var i = 1; i < monthsCount; i++)
            {
                var prevTotal = monthTotals[i - 1];
                if (prevTotal <= 0)
                    continue;

                var prevByProduct = ByProduct(monthLines[ordered[i - 1].Id]);
                var curByProduct = ByProduct(monthLines[ordered[i].Id]);
                foreach (var kv in prevByProduct)
                {
                    if (kv.Value < prevTotal * 0.05m)
                        continue;

                    curByProduct.TryGetValue(kv.Key, out var cur);
                    var drop = Math.Round((kv.Value - cur) / kv.Value * 100, 1);
                    if (drop > 0 && (worstProduct is null || drop > worstProduct.Value.Drop))
                        worstProduct = (i, kv.Key.Product, kv.Value, cur, drop);
                }
            }
        }

        if (worstProduct is null)
        {
            rules.Add(new AnalysisRule
            {
                Title = "بزرگ‌ترین افت محصول در دوره",
                Status = hasTrend ? RuleStatus.Good : RuleStatus.Info,
                Value = "—",
                Source = hasTrend
                    ? "مقایسهٔ فروش هر محصول در همهٔ مسیرهای بین ماه‌ها"
                    : "برای مقایسهٔ محصول‌به‌محصول حداقل دو ماه لازم است",
                Message = hasTrend
                    ? "در هیچ محصول مهمی افت ماه‌به‌ماه دیده نشد."
                    : "با یک ماه، روند محصول‌ها قابل بررسی نیست."
            });
        }
        else
        {
            var w = worstProduct.Value;
            rules.Add(new AnalysisRule
            {
                Title = "بزرگ‌ترین افت محصول در دوره",
                Status = w.Drop < 50 ? RuleStatus.Good : RuleStatus.Watch,
                Value = $"{w.Drop:N1}٪",
                Source = $"فروش «{w.Product}»: {monthLabels[w.Index - 1]} {Money(w.Prev)} ← {monthLabels[w.Index]} {Money(w.Cur)}",
                Message = w.Drop < 50
                    ? "بزرگ‌ترین افت محصول نسبت به ماه قبل‌تر کمتر از ۵۰٪ است."
                    : "فروش این محصول نسبت به ماه قبل‌تر بیش از نیمی کاهش یافته است؛ بررسی شود."
            });
        }

        rules.Add(new AnalysisRule
        {
            Title = "تمرکز فروش دوره",
            Status = topShare is null ? RuleStatus.Info : topShare > 60 ? RuleStatus.Watch : RuleStatus.Good,
            Value = topShare is null ? "—" : $"{topShare.Value:N1}٪",
            Source = topShare is null
                ? "برای محاسبه، مبلغ فروش اقلام لازم است"
                : $"فروش «{topProduct.Key.Product}» در کل دوره {Money(topProduct.Value)} ÷ جمع فروش دوره {Money(periodTotal)}",
            Message = topShare switch
            {
                null => "مبلغ فروشی در دوره ثبت نشده است.",
                > 60 => "بیش از نیمی از فروش دوره به یک محصول وابسته است؛ ریسک تمرکز دارد.",
                _ => "ترکیب فروش در دوره متنوع است."
            }
        });

        var notes = new List<string>
        {
            "مبالغ فروش به میلیون ریال است؛ مقدار تولید و فروش هر قلم با واحد خودش در گزارش ذخیره می‌شود.",
            $"این تحلیل روند {FaDigits.Digits(monthsCount.ToString())} ماه گزارش ثبت‌شدهٔ شرکت را بررسی می‌کند (مشابه نقشهٔ روند محصولات)، نه فقط آخرین ماه را."
        };
        if (!hasTrend)
            notes.Add("برای تحلیل روند و پیش‌بینی، حداقل دو ماه گزارش فعالیت لازم است.");
        else if (forecast is not null)
            notes.Add("پیش‌بینی فروش ماه بعد با روند خطی چند ماه اخیر (حداقل ۲ نقطه) محاسبه شده است.");
        else
            notes.Add("برای پیش‌بینی، حداقل دو ماه گزارش فعالیت لازم است.");

        var seriesMonths = ordered
            .Select((a, i) => new ActivitySeriesMonth
            {
                Year = a.PeriodYear,
                Month = a.PeriodMonth,
                Label = monthLabels[i],
                TotalSales = monthTotals[i]
            })
            .ToList();

        var productNames = ordered
            .SelectMany(a => monthLines[a.Id])
            .Where(l => !string.IsNullOrWhiteSpace(l.ProductName))
            .Select(l => l.ProductName.Trim())
            .Distinct(StringComparer.Ordinal)
            .ToList();

        var seriesProducts = productNames
            .Select(name => new ActivitySeriesProduct
            {
                Name = name,
                Values = ordered
                    .Select(a => monthLines[a.Id]
                        .Where(l => string.Equals(l.ProductName.Trim(), name, StringComparison.Ordinal))
                        .Sum(l => l.SalesAmount ?? 0))
                    .ToList()
            })
            .Where(p => p.Values.Sum() > 0)
            .OrderByDescending(p => p.Values.Sum())
            .ToList();

        return new ActivityAnalysisResult
        {
            CompanyName = company.Name,
            PeriodLabel = monthsCount <= 1 ? monthLabels[0] : $"{monthLabels[0]} تا {monthLabels[^1]}",
            MonthsCount = monthsCount,
            TotalSales = periodTotal,
            Metrics = metrics,
            Rules = rules,
            Notes = notes,
            SeriesMonths = seriesMonths,
            SeriesProducts = seriesProducts
        };
    }

    private static (int Year, int Month) NextMonth(int year, int month) =>
        month == 12 ? (year + 1, 1) : (year, month + 1);

    private static string MonthLabel(int year, int month) => FaDigits.Digits($"{year}/{month:00}");

    private static decimal? ForecastNextMonth(
        List<PeriodActivity> ordered,
        Dictionary<int, List<ActivityLine>> monthLines)
    {
        var history = ordered
            .TakeLast(4)
            .Select(a => monthLines[a.Id].Sum(l => l.SalesAmount ?? 0))
            .ToList();

        if (history.Count < 2)
            return null;

        // رگرسیون خطی ساده روی ترتیب ماه‌های موجود؛ نتیجه پیش‌بینی ماه بعد است.
        var xs = Enumerable.Range(0, history.Count).Select(i => (decimal)i).ToList();
        var ys = history;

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
