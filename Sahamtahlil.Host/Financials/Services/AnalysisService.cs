using Sahamtahlil.Domain.Exceptions;
using Sahamtahlil.Host.Financials.Data;
using Sahamtahlil.Host.Financials.Entities;

namespace Sahamtahlil.Host.Financials.Services;

public sealed class AnalysisMetricRow
{
    public string Title { get; init; } = "";
    public decimal? Current { get; init; }
    public decimal? Previous { get; init; }
    public decimal? ChangePercent { get; init; }
    public decimal? Forecast { get; init; }
    public bool IsPercent { get; init; }
}

public enum RuleStatus
{
    Good = 1,
    Watch = 2,
    Bad = 3,
    Info = 4
}

public sealed class AnalysisRule
{
    public string Title { get; init; } = "";
    public RuleStatus Status { get; init; }
    public string Value { get; init; } = "";
    public string Source { get; init; } = "";
    public string Message { get; init; } = "";
}

public sealed class AnalysisResult
{
    public string CompanyName { get; init; } = "";
    public CompanyProfile Profile { get; init; }
    public string PeriodLabel { get; init; } = "";
    public AnalysisBasis Basis { get; init; }
    public List<AnalysisMetricRow> Metrics { get; init; } = new();
    public List<AnalysisRule> Rules { get; init; } = new();
    public List<string> Notes { get; init; } = new();
}

public sealed class AnalysisService
{
    private readonly IFinancialsUnitOfWork _uow;

    public AnalysisService(IFinancialsUnitOfWork uow) => _uow = uow;

    public async Task<AnalysisResult> AnalyzeAsync(int companyId, int reportId, AnalysisBasis basis)
    {
        var company = await _uow.Companies.GetByIdAsync(companyId)
            ?? throw new BusinessRuleException("شرکت موردنظر پیدا نشد.");

        var current = await _uow.Reports.GetWithFiguresAsync(reportId)
            ?? throw new BusinessRuleException("گزارش موردنظر پیدا نشد.");

        var reports = await _uow.Reports.GetByCompanyAsync(companyId);
        var figures = await _uow.Reports.GetFiguresAsync(reports.Select(r => r.Id).ToList());

        var sameType = reports
            .Where(r => r.PeriodType == current.PeriodType)
            .OrderBy(r => r.PeriodYear)
            .ThenBy(r => r.PeriodMonth)
            .ToList();

        var previous = sameType
            .Where(r => r.Id != current.Id &&
                        (r.PeriodYear < current.PeriodYear ||
                         (r.PeriodYear == current.PeriodYear && r.PeriodMonth < current.PeriodMonth)))
            .LastOrDefault();

        decimal? Pick(IEnumerable<PeriodFigure> set, FinancialItem item)
        {
            var list = set.Where(f => f.Item == item).ToList();
            var preferred = list.FirstOrDefault(f => f.IsConsolidated == (basis == AnalysisBasis.Consolidated));
            return (preferred ?? list.FirstOrDefault())?.Value;
        }

        List<PeriodFigure> FiguresOf(int id) => figures.Where(f => f.PeriodReportId == id).ToList();

        var currentFigures = FiguresOf(current.Id);
        var previousFigures = previous is null ? new List<PeriodFigure>() : FiguresOf(previous.Id);

        var currentAssetsTotal = Pick(currentFigures, FinancialItem.TotalAssets);
        var previousAssetsTotal = previous is null ? null : Pick(previousFigures, FinancialItem.TotalAssets);
        var averageAssets = currentAssetsTotal is > 0
            ? (previousAssetsTotal is > 0
                ? Math.Round((currentAssetsTotal.Value + previousAssetsTotal.Value) / 2, 0)
                : currentAssetsTotal.Value)
            : (decimal?)null;

        var metrics = new List<AnalysisMetricRow>
        {
            Row(FinancialItem.Revenue),
            Row(FinancialItem.GrossProfit),
            Row(FinancialItem.OperatingProfit),
            Row(FinancialItem.OtherOperatingIncome),
            Row(FinancialItem.NetProfit),
            Row(FinancialItem.TotalAssets),
            Row(FinancialItem.TotalEquity),
            Row(FinancialItem.OperatingCashFlow)
        };

        AnalysisMetricRow Row(FinancialItem item)
        {
            var cur = Pick(currentFigures, item);
            var prev = Pick(previousFigures, item);
            decimal? change = cur is not null && prev is not null && prev.Value != 0
                ? Math.Round((cur.Value - prev.Value) / Math.Abs(prev.Value) * 100, 1)
                : null;

            return new AnalysisMetricRow
            {
                Title = item.Title(),
                Current = cur,
                Previous = prev,
                ChangePercent = change,
                Forecast = ForecastSeries(item, cur)
            };
        }

        decimal? ForecastSeries(FinancialItem item, decimal? cur)
        {
            if (cur is null)
                return null;

            var points = sameType
                .Select(r => (r.Id, Value: Pick(FiguresOf(r.Id), item)))
                .Where(p => p.Value is not null)
                .TakeLast(3)
                .Select(p => p.Value!.Value)
                .ToList();

            if (points.Count < 2)
                return null;

            var growths = new List<decimal>();
            for (var i = 1; i < points.Count; i++)
            {
                if (points[i - 1] != 0)
                    growths.Add((points[i] - points[i - 1]) / Math.Abs(points[i - 1]));
            }

            if (growths.Count == 0)
                return null;

            var average = growths.Average();
            return Math.Round(cur.Value * (1 + average), 0);
        }

        if (company.Profile != CompanyProfile.Investment)
        {
            var revenue = Pick(currentFigures, FinancialItem.Revenue);
            if (revenue is > 0)
            {
                var gross = Pick(currentFigures, FinancialItem.GrossProfit);
                var operating = Pick(currentFigures, FinancialItem.OperatingProfit);
                var net = Pick(currentFigures, FinancialItem.NetProfit);

                if (gross is not null)
                    metrics.Add(MarginRow("حاشیه سود ناخالص", gross.Value / revenue.Value));
                if (operating is not null)
                    metrics.Add(MarginRow("حاشیه سود عملیاتی", operating.Value / revenue.Value));
                if (net is not null)
                    metrics.Add(MarginRow("حاشیه سود خالص", net.Value / revenue.Value));
            }
        }

        AnalysisMetricRow MarginRow(string title, decimal ratio) => new()
        {
            Title = title,
            Current = Math.Round(ratio * 100, 1),
            IsPercent = true
        };

        // ===== قوانین تحلیل: هر قاعده منبعش (کدام دو عدد) را نشان می‌دهد =====
        var rules = new List<AnalysisRule>();
        var yoy = sameType.FirstOrDefault(r =>
            r.Id != current.Id &&
            r.PeriodYear == current.PeriodYear - 1 &&
            r.PeriodMonth == current.PeriodMonth);
        var yoyFigures = yoy is null ? new List<PeriodFigure>() : FiguresOf(yoy.Id);

        static string Money(decimal? value) => value?.ToString("N0") ?? "—";

        void AddRule(string title, RuleStatus status, string value, string source, string message) =>
            rules.Add(new AnalysisRule { Title = title, Status = status, Value = value, Source = source, Message = message });

        void GrowthRule(string title, FinancialItem item)
        {
            var cur = Pick(currentFigures, item);
            var old = Pick(yoyFigures, item);

            if (cur is null || old is null)
            {
                AddRule(title, RuleStatus.Info, "—",
                    $"دادهٔ «{item.Title()}» در دورهٔ مشابه سال قبل موجود نیست",
                    "برای مقایسهٔ سال‌به‌سال، گزارش همان دوره از سال قبل لازم است.");
                return;
            }

            if (old.Value == 0)
            {
                AddRule(title, RuleStatus.Info, "—", $"مقدار سال قبل صفر است ({Money(old)})",
                    "درصد رشد با دورهٔ پایهٔ صفر محاسبه نمی‌شود.");
                return;
            }

            var growth = Math.Round((cur.Value - old.Value) / Math.Abs(old.Value) * 100, 1);
            var status = growth >= 10 ? RuleStatus.Good : growth >= 0 ? RuleStatus.Watch : RuleStatus.Bad;
            var message = growth >= 10 ? "رشد سال‌به‌سال مطلوب."
                : growth >= 0 ? "رشد کم یا رکود نسبت به سال قبل."
                : "افت نسبت به دورهٔ مشابه سال قبل.";

            AddRule(title, status, $"{growth:N1}٪",
                $"{item.Title()}: {Money(cur)} ÷ {Money(old)} (دورهٔ مشابه سال قبل)", message);
        }

        GrowthRule("رشد فروش (سال‌به‌سال)", FinancialItem.Revenue);
        GrowthRule("رشد سود خالص (سال‌به‌سال)", FinancialItem.NetProfit);

        // کیفیت سود: نسبت جریان نقد عملیاتی به سود خالص
        var netProfit = Pick(currentFigures, FinancialItem.NetProfit);
        var operatingCash = Pick(currentFigures, FinancialItem.OperatingCashFlow);
        if (netProfit is > 0 && operatingCash is not null)
        {
            var ratio = Math.Round(operatingCash.Value / netProfit.Value, 2);
            var status = ratio >= 1 ? RuleStatus.Good : ratio >= 0.5m ? RuleStatus.Watch : RuleStatus.Bad;
            var message = ratio >= 1 ? "سود با نقد عملیاتی پشتیبانی می‌شود."
                : ratio >= 0.5m ? "بخشی از سود نقدی نیست؛ فروش نسیه یا اقلام غیرنقدی را بررسی کنید."
                : "سود بدون پشتوانهٔ نقد عملیاتی؛ کیفیت سود پایین است.";
            AddRule("کیفیت سود (نقد به سود)", status, ratio.ToString("N2"),
                $"جریان نقد عملیاتی: {Money(operatingCash)} ÷ سود خالص: {Money(netProfit)}", message);
        }
        else
        {
            AddRule("کیفیت سود (نقد به سود)", RuleStatus.Info, "—",
                "جریان نقد عملیاتی یا سود خالص در دسترس نیست", "برای این قاعده هر دو عدد لازم است.");
        }

        // حاشیه ناخالص و تغییر آن (برای پروفایل سرمایه‌گذاری معنا ندارد)
        if (company.Profile != CompanyProfile.Investment)
        {
            var revenue = Pick(currentFigures, FinancialItem.Revenue);
            var gross = Pick(currentFigures, FinancialItem.GrossProfit);
            var yoyRevenue = Pick(yoyFigures, FinancialItem.Revenue);
            var yoyGross = Pick(yoyFigures, FinancialItem.GrossProfit);

            if (revenue is > 0 && gross is not null)
            {
                var margin = Math.Round(gross.Value / revenue.Value * 100, 1);
                var change = yoyRevenue is > 0 && yoyGross is not null
                    ? Math.Round((gross.Value / revenue.Value - yoyGross.Value / yoyRevenue.Value) * 100, 1)
                    : (decimal?)null;

                var status = change is null ? RuleStatus.Info
                    : change < -2 ? RuleStatus.Bad
                    : change < 0 ? RuleStatus.Watch
                    : RuleStatus.Good;

                var message = change is null ? "دورهٔ مشابه سال قبل برای مقایسهٔ حاشیه موجود نیست."
                    : change < -2 ? "فشردگی محسوس حاشیهٔ ناخالص نسبت به سال قبل."
                    : change < 0 ? "کاهش خفیف حاشیهٔ ناخالص."
                    : "حاشیهٔ ناخالص پایدار یا بهتر از سال قبل.";

                AddRule("حاشیه سود ناخالص", status,
                    change is null ? $"{margin:N1}٪" : $"{margin:N1}٪ ({change:+0.0;-0.0} واحد)",
                    $"سود ناخالص {Money(gross)} ÷ فروش {Money(revenue)}" +
                    (yoyGross is not null && yoyRevenue is > 0 ? $" · سال قبل: {Money(yoyGross)} ÷ {Money(yoyRevenue)}" : ""),
                    message);
            }
        }

        // حاشیه جریان نقدی عملیاتی: از هر ۱۰۰ ریال فروش چه مقدار نقد عملیاتی برمی‌گردد
        if (company.Profile != CompanyProfile.Investment)
        {
            var revenueForCashMargin = Pick(currentFigures, FinancialItem.Revenue);
            if (revenueForCashMargin is > 0 && operatingCash is not null)
            {
                var margin = Math.Round(operatingCash.Value / revenueForCashMargin.Value * 100, 1);
                var status = margin >= 10 ? RuleStatus.Good : margin >= 0 ? RuleStatus.Watch : RuleStatus.Bad;
                var message = margin >= 10 ? "بخش خوبی از فروش به نقد عملیاتی تبدیل می‌شود."
                    : margin >= 0 ? "بازگشت نقد فروش کم است؛ بخش زیادی از سرمایه در گردش مصرف می‌شود."
                    : "عملیات نقد مصرف می‌کند تا تولید کند؛ فشار شدید سرمایه در گردش.";
                AddRule("حاشیه جریان نقدی عملیاتی", status, $"{margin:N1}٪",
                    $"جریان نقد عملیاتی {Money(operatingCash)} ÷ فروش {Money(revenueForCashMargin)}", message);
            }
        }

        // نسبت بدهی
        var assets = currentAssetsTotal;
        var liabilities = Pick(currentFigures, FinancialItem.TotalLiabilities);
        if (assets is > 0 && liabilities is not null)
        {
            var ratio = Math.Round(liabilities.Value / assets.Value * 100, 1);
            var status = ratio < 50 ? RuleStatus.Good : ratio <= 70 ? RuleStatus.Watch : RuleStatus.Bad;
            var message = ratio < 50 ? "ساختار مالی متعادل."
                : ratio <= 70 ? "بدهی نسبتاً بالا؛ روند تأمین مالی را دنبال کنید."
                : "بدهی بالای ۷۰٪ دارایی؛ ریسک مالی بالا.";
            AddRule("نسبت بدهی", status, $"{ratio:N1}٪",
                $"جمع بدهی‌ها {Money(liabilities)} ÷ جمع دارایی‌ها {Money(assets)}", message);
        }

        // نسبت بدهی به حقوق مالکانه (اهرم مالی): به ازای هر ریال سرمایهٔ مالکان چقدر بدهی هست
        var equityForLeverage = Pick(currentFigures, FinancialItem.TotalEquity);
        if (liabilities is not null && equityForLeverage is > 0)
        {
            var ratio = Math.Round(liabilities.Value / equityForLeverage.Value, 2);
            var status = ratio < 1 ? RuleStatus.Good : ratio <= 2 ? RuleStatus.Watch : RuleStatus.Bad;
            var message = ratio < 1 ? "بدهی کمتر از سرمایهٔ مالکان است؛ اهرم مالی متعادل."
                : ratio <= 2 ? "به ازای هر ۱ ریال سرمایهٔ مالکان تا ۲ ریال بدهی هست؛ اهرم بالا."
                : "بدهی بیش از دو برابر سرمایهٔ مالکان؛ وابستگی شدید به تأمین مالی بیرونی.";
            AddRule("نسبت بدهی به حقوق مالکانه", status, ratio.ToString("N2"),
                $"جمع بدهی‌ها {Money(liabilities)} ÷ حقوق مالکانه {Money(equityForLeverage)}", message);
        }

        // نسبت جاری
        var currentAssets = Pick(currentFigures, FinancialItem.CurrentAssets);
        var currentLiabilities = Pick(currentFigures, FinancialItem.CurrentLiabilities);
        if (currentAssets is not null && currentLiabilities is > 0)
        {
            var ratio = Math.Round(currentAssets.Value / currentLiabilities.Value, 2);
            var status = ratio >= 1.5m ? RuleStatus.Good : ratio >= 1 ? RuleStatus.Watch : RuleStatus.Bad;
            var message = ratio >= 1.5m ? "نقدینگی کوتاه‌مدت مناسب."
                : ratio >= 1 ? "نسبت جاری در محدودهٔ مرزی؛ هزینه‌های نزدیک را بسنجید."
                : "دارایی جاری کمتر از بدهی جاری؛ ریسک نقدینگی.";
            AddRule("نسبت جاری", status, ratio.ToString("N2"),
                $"دارایی جاری {Money(currentAssets)} ÷ بدهی جاری {Money(currentLiabilities)}", message);
        }

        // نسبت سریع: دارایی جاری بدون اتکا به فروش موجودی
        var quickInventory = Pick(currentFigures, FinancialItem.Inventory);
        if (currentAssets is not null && currentLiabilities is > 0)
        {
            var quickAssets = currentAssets.Value - (quickInventory ?? 0);
            var ratio = Math.Round(quickAssets / currentLiabilities.Value, 2);
            var status = ratio >= 1 ? RuleStatus.Good : ratio >= 0.7m ? RuleStatus.Watch : RuleStatus.Bad;
            var message = ratio >= 1 ? "بدون فروش موجودی هم بدهی جاری پوشش داده می‌شود."
                : ratio >= 0.7m ? "پوشش سریع در محدودهٔ مرزی؛ وصول مطالبات را پایش کنید."
                : "بدون فروش موجودی، پوشش بدهی جاری کافی نیست.";
            AddRule("نسبت سریع", status, ratio.ToString("N2"),
                $"(دارایی جاری {Money(currentAssets)} − موجودی {Money(quickInventory ?? 0)}) ÷ بدهی جاری {Money(currentLiabilities)}" +
                (quickInventory is null ? " · موجودی گزارش نشده و صفر فرض شد" : ""),
                message);
        }

        // نسبت نقد: فقط موجودی نقد در برابر بدهی جاری
        var cashForRatio = Pick(currentFigures, FinancialItem.Cash);
        if (cashForRatio is not null && currentLiabilities is > 0)
        {
            var ratio = Math.Round(cashForRatio.Value / currentLiabilities.Value, 2);
            var status = ratio >= 0.5m ? RuleStatus.Good : ratio >= 0.2m ? RuleStatus.Watch : RuleStatus.Bad;
            var message = ratio >= 0.5m ? "نقد کافی برای پوشش فوری بدهی جاری."
                : ratio >= 0.2m ? "نقد محدود است؛ بخشی از پرداخت‌ها به وصول مطالبات گره می‌خورد."
                : "نقد در برابر بدهی جاری بسیار کم است؛ ریسک نقدینگی کوتاه‌مدت.";
            AddRule("نسبت نقد", status, ratio.ToString("N2"),
                $"موجودی نقد {Money(cashForRatio)} ÷ بدهی جاری {Money(currentLiabilities)}", message);
        }

        // پوشش هزینه مالی (هزینه در کدال معمولاً منفی ثبت می‌شود؛ قدرمطلق ملاک است)
        var financeCosts = Pick(currentFigures, FinancialItem.FinanceCosts);
        var operatingProfit = Pick(currentFigures, FinancialItem.OperatingProfit);
        if (financeCosts is not null && financeCosts.Value != 0 && operatingProfit is not null)
        {
            var finance = Math.Abs(financeCosts.Value);
            var ratio = Math.Round(operatingProfit.Value / finance, 2);
            var status = ratio >= 3 ? RuleStatus.Good : ratio >= 2 ? RuleStatus.Watch : RuleStatus.Bad;
            var message = ratio >= 3 ? "سود عملیاتی هزینهٔ مالی را با حاشیهٔ اطمینان می‌پوشاند."
                : ratio >= 2 ? "پوشش هزینهٔ مالی در محدودهٔ قابل‌قبول."
                : "سود عملیاتی کفاف هزینهٔ مالی را نمی‌دهد.";
            AddRule("پوشش هزینه مالی", status, ratio.ToString("N2"),
                $"سود عملیاتی {Money(operatingProfit)} ÷ هزینهٔ مالی {Money(finance)}", message);
        }

        // جریان نقد عملیاتی
        if (operatingCash is not null)
        {
            var status = operatingCash.Value > 0 ? RuleStatus.Good : RuleStatus.Bad;
            AddRule("جریان نقد عملیاتی", status, Money(operatingCash),
                $"خالص جریان نقد حاصل از فعالیت‌های عملیاتی در این دوره",
                operatingCash.Value > 0 ? "کسب‌وکار از عملیات خود نقد تولید می‌کند." : "جریان نقد عملیاتی منفی است.");
        }

        // بازده حقوق مالکانه
        var equity = Pick(currentFigures, FinancialItem.TotalEquity);
        if (equity is > 0 && netProfit is not null)
        {
            var roe = Math.Round(netProfit.Value / equity.Value * 100, 1);
            var status = roe >= 20 ? RuleStatus.Good : roe >= 8 ? RuleStatus.Watch : RuleStatus.Bad;
            var message = roe >= 20 ? "بازده حقوق مالکانه مطلوب."
                : roe >= 8 ? "بازده متعارف؛ روند آن را پایش کنید."
                : "بازده پایین نسبت به سرمایهٔ مالکان.";
            AddRule("بازده حقوق مالکانه", status, $"{roe:N1}٪",
                $"سود خالص {Money(netProfit)} ÷ حقوق مالکانه {Money(equity)}", message);
        }

        // سازگاری سود هر سهم: EPS گزارش‌شده با «سود خالص ÷ سرمایه» (نرخ اسمی ۱۰۰۰ ریال)
        var eps = Pick(currentFigures, FinancialItem.EpsBasic);
        var shareCapital = Pick(currentFigures, FinancialItem.ShareCapital);
        if (eps is not null && netProfit is not null && shareCapital is > 0)
        {
            var expected = Math.Round(netProfit.Value / shareCapital.Value * 1000, 0);
            var epsSource = $"سود هر سهم {Money(eps)} ریال · سود خالص {Money(netProfit)} ÷ سرمایه {Money(shareCapital)} × ۱۰۰۰ = {expected:N0} ریال";
            if (expected == 0)
            {
                AddRule("سازگاری سود هر سهم", RuleStatus.Info, "—", epsSource,
                    "محاسبهٔ سود هر سهم از سود خالص و سرمایه ممکن نیست.");
            }
            else
            {
                var diffPercent = Math.Round(Math.Abs(eps.Value - expected) / Math.Abs(expected) * 100, 1);
                if (diffPercent <= 2)
                {
                    AddRule("سازگاری سود هر سهم", RuleStatus.Good, $"{eps.Value:N0} ریال", epsSource,
                        "سود هر سهم گزارش‌شده با سود خالص و سرمایه می‌خواند.");
                }
                else
                {
                    AddRule("سازگاری سود هر سهم", RuleStatus.Info, $"{eps.Value:N0} ریال ({diffPercent:N1}٪ اختلاف)", epsSource,
                        "این اختلاف معمولاً طبیعی است: سود هر سهم معمولاً از «سود ویژه» (با احتساب فعالیت‌های متوقف‌شده و اقلام ویژه) محاسبه می‌شود، نه از سود خالص دوره.");
                }
            }
        }
        else
        {
            AddRule("سازگاری سود هر سهم", RuleStatus.Info, "—",
                "سود هر سهم، سود خالص یا سرمایه در دسترس نیست", "برای این قاعده هر سه عدد لازم است.");
        }

        // بازده دارایی‌ها (میانگین دارایی دورهٔ جاری و دوره قبل)
        if (averageAssets is > 0 && netProfit is not null)
        {
            var roa = Math.Round(netProfit.Value / averageAssets.Value * 100, 1);
            var status = roa >= 12 ? RuleStatus.Good : roa >= 4 ? RuleStatus.Watch : RuleStatus.Bad;
            var message = roa >= 12 ? "هر ۱۰۰ ریال دارایی شرکت سود خالص قابل‌قبولی ساخته است."
                : roa >= 4 ? "بازده دارایی متعارف ولی پایین؛ آن را با هزینهٔ تأمین مالی و روند سال‌های قبل بسنجید."
                : "دارایی‌ها سود کافی تولید نمی‌کنند؛ ساختار دارایی یا حاشیهٔ سود را بررسی کنید.";
            var averageBasis = previousAssetsTotal is > 0
                ? $"میانگین دارایی‌ها ({Money(currentAssetsTotal)} + {Money(previousAssetsTotal)}) ÷ ۲"
                : "میانگین دوره‌ای در دسترس نیست؛ ماندهٔ پایان دوره مبناست";

            AddRule("بازده دارایی‌ها (ROA)", status, $"{roa:N1}٪",
                $"سود خالص {Money(netProfit)} ÷ دارایی‌ها {Money(averageAssets)} · {averageBasis}", message);
        }

        // گردش دارایی‌ها
        var revenueForTurnover = Pick(currentFigures, FinancialItem.Revenue);
        if (averageAssets is > 0 && revenueForTurnover is not null)
        {
            var turnover = Math.Round(revenueForTurnover.Value / averageAssets.Value, 2);
            AddRule("گردش دارایی‌ها", RuleStatus.Info, $"{turnover:N2} بار",
                $"فروش {Money(revenueForTurnover)} ÷ میانگین دارایی‌ها {Money(averageAssets)}",
                "هر واحد دارایی این مقدار فروش تولید می‌کند؛ تفسیر آن با مقایسهٔ روند و هم‌صنعت معنا دارد.");
        }

        // نسبت‌های فعالیت: گردش موجودی و وصول مطالبات
        var inventory = Pick(currentFigures, FinancialItem.Inventory);
        var previousInventory = previous is null ? null : Pick(previousFigures, FinancialItem.Inventory);
        var receivables = Pick(currentFigures, FinancialItem.AccountsReceivable);
        var previousReceivables = previous is null ? null : Pick(previousFigures, FinancialItem.AccountsReceivable);
        var periodDays = 30 * current.PeriodMonth;

        if (company.Profile != CompanyProfile.Investment)
        {
            var cogs = Pick(currentFigures, FinancialItem.CostOfSales);
            if (inventory is > 0 && cogs is not null)
            {
                var averageInventory = previousInventory is > 0
                    ? Math.Round((inventory.Value + previousInventory.Value) / 2, 0)
                    : inventory.Value;
                var turnover = Math.Round(Math.Abs(cogs.Value) / averageInventory, 2);
                var daysOnHand = turnover > 0 ? Math.Round(periodDays / turnover, 0) : (decimal?)null;
                AddRule("گردش موجودی کالا", RuleStatus.Info,
                    daysOnHand is null ? $"{turnover:N2} بار" : $"{turnover:N2} بار (~{daysOnHand:N0} روز)",
                    $"بهای تمام‌شده {Money(Math.Abs(cogs.Value))} ÷ میانگین موجودی {Money(averageInventory)}",
                    "تعداد بار گردش موجودی در دوره؛ کاهش آن یعنی خواب سرمایه در انبار.");
            }
        }

        if (receivables is > 0 && revenueForTurnover is > 0)
        {
            var averageReceivables = previousReceivables is > 0
                ? Math.Round((receivables.Value + previousReceivables.Value) / 2, 0)
                : receivables.Value;
            var turnover = Math.Round(revenueForTurnover.Value / averageReceivables, 2);

            AddRule("گردش حساب‌های دریافتنی", RuleStatus.Info, $"{turnover:N2} بار",
                $"فروش {Money(revenueForTurnover)} ÷ میانگین دریافتنی‌ها {Money(averageReceivables)}",
                "تعداد بار وصول مطالبات تجاری در دوره.");

            if (turnover > 0)
            {
                var days = Math.Round(periodDays / turnover, 0);
                var daysStatus = days <= 60 ? RuleStatus.Good : days <= 90 ? RuleStatus.Watch : RuleStatus.Bad;
                var daysMessage = days <= 60 ? "مطالبات نسبتاً سریع وصول می‌شود."
                    : days <= 90 ? "دورهٔ وصول در محدودهٔ مرزی؛ روند آن را پایش کنید."
                    : "وصول مطالبات کند است؛ ریسک نقدینگی و مطالبات مشکوک را بررسی کنید.";
                AddRule("دورهٔ وصول مطالبات", daysStatus, $"{days:N0} روز",
                    $"{periodDays} روز دوره ÷ گردش {turnover:N2}",
                    daysMessage);
            }
        }

        var notes = new List<string>
        {
            basis == AnalysisBasis.Consolidated
                ? "مبنای تحلیل: صورت‌های تلفیقی."
                : "مبنای تحلیل: صورت‌های غیرتلفیقی."
        };

        if (company.Profile == CompanyProfile.Investment)
            notes.Add("برای پروفایل سرمایه‌گذاری، بهای تمام‌شده و حاشیه ناخالص محاسبه نمی‌شود.");

        // گاهی حاشیهٔ عملیاتی از ناخالص بیشتر می‌شود (سایر درآمدهای عملیاتی)؛ بدون توضیح گیج‌کننده است
        if (company.Profile != CompanyProfile.Investment)
        {
            var grossForNote = Pick(currentFigures, FinancialItem.GrossProfit);
            var operatingForNote = Pick(currentFigures, FinancialItem.OperatingProfit);
            if (grossForNote is not null && operatingForNote is not null && operatingForNote.Value > grossForNote.Value)
            {
                var otherIncome = Pick(currentFigures, FinancialItem.OtherOperatingIncome);
                var sgaForNote = Pick(currentFigures, FinancialItem.SgaExpenses);
                var derived = otherIncome ?? (sgaForNote is null
                    ? (decimal?)null
                    : operatingForNote.Value - (grossForNote.Value + sgaForNote.Value));

                var amount = "";
                if (derived is not null)
                {
                    var revenueForNote = Pick(currentFigures, FinancialItem.Revenue);
                    amount = otherIncome is not null
                        ? $" سایر درآمدهای عملیاتی این دوره: {derived.Value:N0} میلیون ریال"
                        : $" سایر درآمدهای عملیاتی این دوره (محاسبه‌شده از اختلاف): ≈{derived.Value:N0} میلیون ریال";
                    if (revenueForNote is > 0)
                        amount += $" ({Math.Round(derived.Value / revenueForNote.Value * 100, 1):N1}٪ فروش)";
                }

                notes.Add("حاشیهٔ سود عملیاتی از حاشیهٔ ناخالص بیشتر است چون «سایر درآمدهای عملیاتی» (مثل سود سهام یا تسعیر ارز) در سود عملیاتی لحاظ می‌شود ولی در سود ناخالص نه." + amount);
            }
        }

        if (company.Profile != CompanyProfile.Investment && (inventory is null || receivables is null))
            notes.Add("برای نسبت‌های گردش موجودی و دریافتنی، اقلام «موجودی مواد و کالا» و «حساب‌های دریافتنی تجاری» را در گزارش وارد کنید.");

        if (previous is null)
        {
            notes.Add("این اولین گزارش هم‌نوع این شرکت است؛ مقایسه و پیش‌بینی ممکن نیست.");
        }
        else
        {
            notes.Add($"مقایسه با دورهٔ قبل: {FaDigits.PeriodLabel(previous.PeriodType, previous.PeriodYear, previous.PeriodMonth)}.");
            notes.Add("پیش‌بینی، میانگین رشد دوره‌های اخیر را ادامه می‌دهد و تخمینی است، نه قطعی.");
        }

        if (current.PeriodType != PeriodType.Annual)
        {
            var factor = 12m / current.PeriodMonth;
            var revenue = Pick(currentFigures, FinancialItem.Revenue);
            var net = Pick(currentFigures, FinancialItem.NetProfit);
            if (revenue is not null)
                notes.Add($"فروش سالانه‌شده (تخمین ساده): {Math.Round(revenue.Value * factor, 0):N0} میلیون ریال.");
            if (net is not null)
                notes.Add($"سود خالص سالانه‌شده (تخمین ساده): {Math.Round(net.Value * factor, 0):N0} میلیون ریال.");
        }

        return new AnalysisResult
        {
            CompanyName = company.Name,
            Profile = company.Profile,
            PeriodLabel = FaDigits.PeriodLabel(current.PeriodType, current.PeriodYear, current.PeriodMonth),
            Basis = basis,
            Metrics = metrics,
            Rules = rules,
            Notes = notes
        };
    }
}
