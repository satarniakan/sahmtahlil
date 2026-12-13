using System.Globalization;
using Sahamtahlil.Domain.Exceptions;
using Sahamtahlil.Host.Financials.Data;
using Sahamtahlil.Host.Financials.Entities;
using Sahamtahlil.Host.Financials.Import.Iccima;

namespace Sahamtahlil.Host.Financials.Services;

public sealed class ShamekhFormModel
{
    public int Id { get; set; }
    public int PeriodYear { get; set; }
    public int PeriodMonth { get; set; }
    public int? PeriodNo { get; set; }
    public decimal? HeadlineAdjusted { get; set; }
    public decimal? HeadlineUnadjusted { get; set; }
    public decimal? IndustryAdjusted { get; set; }
    public decimal? IndustryUnadjusted { get; set; }
    public string? SourceUrl { get; set; }
    public string? Note { get; set; }
}

public sealed class ShamekhMonthRow
{
    public int Id { get; init; }
    public int PeriodYear { get; init; }
    public int PeriodMonth { get; init; }
    public int? PeriodNo { get; init; }
    public string PeriodLabel { get; init; } = "";
    public decimal HeadlineAdjusted { get; init; }
    public decimal? HeadlineUnadjusted { get; init; }
    public decimal? IndustryAdjusted { get; init; }
    public decimal? IndustryUnadjusted { get; init; }
    public ShamekhStatus Status { get; init; }
    public decimal? Delta { get; init; }
    public string? PreviousLabel { get; init; }
    public string? SourceUrl { get; init; }
    public string? Note { get; init; }
}

public sealed class ShamekhTrendPoint
{
    public int PeriodYear { get; init; }
    public int PeriodMonth { get; init; }
    public string Label { get; init; } = "";
    public decimal Value { get; init; }
    public ShamekhStatus Status { get; init; }
}

public sealed class ShamekhOverview
{
    public List<ShamekhMonthRow> Rows { get; init; } = [];
    public List<ShamekhTrendPoint> Points { get; init; } = [];
    public int Window { get; init; }
    public int TotalMonths { get; init; }
    public ShamekhMonthRow? Latest { get; init; }
    public int WorseCount { get; init; }
    public int UnchangedCount { get; init; }
    public int BetterCount { get; init; }
    public int StreakCount { get; init; }
    public ShamekhStatus? StreakStatus { get; init; }
    public decimal? LastDelta { get; init; }
    public string? ComparedToLabel { get; init; }
}

public sealed class ShamekhBulkResult
{
    public List<string> Added { get; init; } = [];
    public List<string> SkippedExisting { get; init; } = [];
    public List<string> Failures { get; init; } = [];
}

public sealed class ShamekhImportResult
{
    public string? Title { get; init; }
    public string? PostUrl { get; init; }
    public int? PeriodYear { get; init; }
    public int? PeriodMonth { get; init; }
    public int? PeriodNo { get; init; }
    public decimal? HeadlineAdjusted { get; init; }
    public decimal? HeadlineUnadjusted { get; init; }
    public decimal? IndustryAdjusted { get; init; }
    public decimal? IndustryUnadjusted { get; init; }
    public int? ExistingId { get; init; }
    public List<string> Warnings { get; init; } = [];
}

/// <summary>
/// شامخ ماهانه: ثبت دستی، خواندن خودکار از PDF اتاق ایران و تحلیل تفسیری روند.
/// قاعدهٔ تفسیر ساده است: زیر ۵۰ «بدتر»، برابر ۵۰ «بدون تغییر»، بالای ۵۰ «بهتر».
/// </summary>
public sealed class ShamekhService
{
    private readonly IFinancialsUnitOfWork _uow;
    private readonly IccimaShamekhClient _client;

    public ShamekhService(IFinancialsUnitOfWork uow, IccimaShamekhClient client)
    {
        _uow = uow;
        _client = client;
    }

    public async Task<ShamekhFormModel?> GetFormAsync(int? id)
    {
        if (id is null or 0)
        {
            var (year, month) = FaDigits.TodayJalali();
            return new ShamekhFormModel { PeriodYear = year, PeriodMonth = month };
        }

        var report = await _uow.Shamekh.GetByIdAsync(id.Value);
        if (report is null)
            return null;

        return new ShamekhFormModel
        {
            Id = report.Id,
            PeriodYear = report.PeriodYear,
            PeriodMonth = report.PeriodMonth,
            PeriodNo = report.PeriodNo,
            HeadlineAdjusted = report.HeadlineAdjusted,
            HeadlineUnadjusted = report.HeadlineUnadjusted,
            IndustryAdjusted = report.IndustryAdjusted,
            IndustryUnadjusted = report.IndustryUnadjusted,
            SourceUrl = report.SourceUrl,
            Note = report.Note
        };
    }

    public async Task<ShamekhOverview> GetOverviewAsync(int window = 12)
    {
        var all = await _uow.Shamekh.GetAllAsync();
        return ShamekhAnalyzer.Build(all, window);
    }

    public async Task<int> SaveAsync(ShamekhFormModel form)
    {
        if (form.PeriodYear is < 1300 or > 1500)
            throw new BusinessRuleException("سال باید یک سال جلالی معتبر (۱۳۰۰ تا ۱۵۰۰) باشد.");

        if (form.PeriodMonth is < 1 or > 12)
            throw new BusinessRuleException("ماه باید بین ۱ تا ۱۲ باشد.");

        if (form.HeadlineAdjusted is null)
            throw new BusinessRuleException("شامخ کل (تعدیل‌شدهٔ فصلی) الزامی است.");

        ValidateRange(form.HeadlineAdjusted, "شامخ کل (تعدیل‌شده)");
        ValidateRange(form.HeadlineUnadjusted, "شامخ کل (تعدیل‌نشده)");
        ValidateRange(form.IndustryAdjusted, "شامخ صنعت (تعدیل‌شده)");
        ValidateRange(form.IndustryUnadjusted, "شامخ صنعت (تعدیل‌نشده)");

        var duplicate = await _uow.Shamekh.FindDuplicateAsync(
            form.PeriodYear, form.PeriodMonth, form.Id == 0 ? null : form.Id);
        if (duplicate is not null)
            throw new BusinessRuleException("برای این ماه قبلاً رکورد شامخ ثبت شده است.");

        ShamekhReport report;
        if (form.Id == 0)
        {
            report = new ShamekhReport();
            await _uow.Shamekh.AddAsync(report);
        }
        else
        {
            report = await _uow.Shamekh.GetByIdAsync(form.Id)
                ?? throw new BusinessRuleException("رکورد شامخ موردنظر پیدا نشد.");
        }

        report.PeriodYear = form.PeriodYear;
        report.PeriodMonth = form.PeriodMonth;
        report.PeriodNo = form.PeriodNo;
        report.HeadlineAdjusted = form.HeadlineAdjusted.Value;
        report.HeadlineUnadjusted = form.HeadlineUnadjusted;
        report.IndustryAdjusted = form.IndustryAdjusted;
        report.IndustryUnadjusted = form.IndustryUnadjusted;
        report.SourceUrl = string.IsNullOrWhiteSpace(form.SourceUrl) ? null : form.SourceUrl.Trim();
        report.Note = string.IsNullOrWhiteSpace(form.Note) ? null : form.Note.Trim();

        await _uow.CompleteAsync();
        return report.Id;
    }

    public async Task DeleteAsync(int id)
    {
        var report = await _uow.Shamekh.GetByIdAsync(id)
            ?? throw new BusinessRuleException("رکورد شامخ موردنظر پیدا نشد.");

        await _uow.Shamekh.DeleteAsync(report);
        await _uow.CompleteAsync();
    }

    /// <summary>گزارش را از سایت اتاق می‌خواند؛ اگر نشانی خالی باشد آخرین گزارش منتشرشده.</summary>
    public async Task<ShamekhImportResult> ImportAsync(string? url, CancellationToken ct = default)
    {
        var doc = await _client.ReadAsync(url, ct);

        var title = ShamekhPdfParser.ParseTitle(doc.Title);
        var values = ShamekhPdfParser.ParseText(ShamekhPdfParser.ExtractText(doc.PdfBytes));

        var warnings = new List<string>();
        if (title.PeriodYear is null || title.PeriodMonth is null)
            warnings.Add("دورهٔ گزارش از عنوان صفحه خوانده نشد؛ سال و ماه را دستی انتخاب کنید.");

        if (values.HeadlineAdjusted is null)
            warnings.Add("عدد شامخ کل از PDF خوانده نشد؛ لطفاً دستی وارد کنید.");

        var missingIndustry = values.IndustryAdjusted is null && values.IndustryUnadjusted is null;
        if (missingIndustry)
            warnings.Add("شامخ صنعت از PDF خوانده نشد؛ اختیاری است.");

        int? existingId = null;
        if (title.PeriodYear is not null && title.PeriodMonth is not null)
        {
            var existing = await _uow.Shamekh.FindDuplicateAsync(title.PeriodYear.Value, title.PeriodMonth.Value);
            existingId = existing?.Id;
        }

        return new ShamekhImportResult
        {
            Title = string.IsNullOrWhiteSpace(doc.Title) ? null : doc.Title,
            PostUrl = doc.PostUrl,
            PeriodYear = title.PeriodYear,
            PeriodMonth = title.PeriodMonth,
            PeriodNo = title.PeriodNo,
            HeadlineAdjusted = values.HeadlineAdjusted,
            HeadlineUnadjusted = values.HeadlineUnadjusted,
            IndustryAdjusted = values.IndustryAdjusted,
            IndustryUnadjusted = values.IndustryUnadjusted,
            ExistingId = existingId,
            Warnings = warnings
        };
    }

    /// <summary>
    /// همهٔ گزارش‌های فهرست اتاق را می‌خواند و ماه‌هایی را که هنوز ثبت نشده‌اند اضافه می‌کند.
    /// برای هر ماه یک درخواست صفحه و یک دانلود PDF می‌زند؛ پیشرفت با <paramref name="progress"/> گزارش می‌شود.
    /// </summary>
    public async Task<ShamekhBulkResult> ImportMissingAsync(
        Action<string>? progress = null, CancellationToken ct = default)
    {
        var entries = await _client.ListAsync(ct);
        var result = new ShamekhBulkResult();

        for (var i = 0; i < entries.Count; i++)
        {
            var entry = entries[i];
            var title = ShamekhPdfParser.ParseTitle(entry.Title);

            if (title.PeriodYear is null || title.PeriodMonth is null)
            {
                result.Failures.Add($"دورهٔ «{entry.Title}» خوانده نشد؛ دستی ثبت کنید.");
                continue;
            }

            var label = ShamekhMonths.PeriodLabel(title.PeriodYear.Value, title.PeriodMonth.Value);
            progress?.Invoke($"در حال خواندن {label} ({FaDigits.Digits((i + 1).ToString())} از {FaDigits.Digits(entries.Count.ToString())})…");

            if (await _uow.Shamekh.FindDuplicateAsync(title.PeriodYear.Value, title.PeriodMonth.Value) is not null)
            {
                result.SkippedExisting.Add(label);
                continue;
            }

            ShamekhReport? pending = null;
            try
            {
                var doc = await _client.ReadAsync(entry.PostUrl, ct);
                var values = ShamekhPdfParser.ParseText(ShamekhPdfParser.ExtractText(doc.PdfBytes));

                if (values.HeadlineAdjusted is null)
                {
                    result.Failures.Add($"عدد شامخ {label} از PDF خوانده نشد.");
                    continue;
                }

                pending = new ShamekhReport
                {
                    PeriodYear = title.PeriodYear.Value,
                    PeriodMonth = title.PeriodMonth.Value,
                    PeriodNo = title.PeriodNo,
                    HeadlineAdjusted = values.HeadlineAdjusted.Value,
                    HeadlineUnadjusted = values.HeadlineUnadjusted,
                    IndustryAdjusted = values.IndustryAdjusted,
                    IndustryUnadjusted = values.IndustryUnadjusted,
                    SourceUrl = doc.PostUrl
                };
                await _uow.Shamekh.AddAsync(pending);
                await _uow.CompleteAsync();

                result.Added.Add(label);
            }
            catch (Exception ex)
            {
                // رکورد ناموفق نباید در ChangeTracker بماند؛ ذخیرهٔ ماه‌های بعدی هم شکست می‌خورد
                if (pending is not null)
                    _uow.Shamekh.Detach(pending);
                result.Failures.Add($"{label}: {ex.Message}");
            }
        }

        return result;
    }

    private static void ValidateRange(decimal? value, string title)
    {
        if (value is < 0 or > 100)
            throw new BusinessRuleException($"{title} باید بین ۰ تا ۱۰۰ باشد.");
    }
}

/// <summary>محاسبات تحلیلی شامخ؛ مستقل از دیتابیس تا قابل تست باشد.</summary>
public static class ShamekhAnalyzer
{
    public static ShamekhOverview Build(IReadOnlyList<ShamekhReport> all, int window)
    {
        var byKey = all.ToDictionary(r => ShamekhMonths.Key(r.PeriodYear, r.PeriodMonth));

        var rows = new List<ShamekhMonthRow>(all.Count);
        foreach (var report in all)
        {
            var (py, pm) = ShamekhMonths.Previous(report.PeriodYear, report.PeriodMonth);
            byKey.TryGetValue(ShamekhMonths.Key(py, pm), out var previous);

            rows.Add(new ShamekhMonthRow
            {
                Id = report.Id,
                PeriodYear = report.PeriodYear,
                PeriodMonth = report.PeriodMonth,
                PeriodNo = report.PeriodNo,
                PeriodLabel = ShamekhMonths.PeriodLabel(report.PeriodYear, report.PeriodMonth),
                HeadlineAdjusted = report.HeadlineAdjusted,
                HeadlineUnadjusted = report.HeadlineUnadjusted,
                IndustryAdjusted = report.IndustryAdjusted,
                IndustryUnadjusted = report.IndustryUnadjusted,
                Status = ShamekhStatusInfo.Classify(report.HeadlineAdjusted),
                Delta = previous is null ? null : report.HeadlineAdjusted - previous.HeadlineAdjusted,
                PreviousLabel = previous is null ? null : ShamekhMonths.PeriodLabel(py, pm),
                SourceUrl = report.SourceUrl,
                Note = report.Note
            });
        }

        var ascending = all
            .OrderBy(r => r.PeriodYear)
            .ThenBy(r => r.PeriodMonth)
            .ToList();

        var take = window > 0 ? Math.Min(window, ascending.Count) : ascending.Count;
        var points = ascending
            .Skip(ascending.Count - take)
            .Select(r => new ShamekhTrendPoint
            {
                PeriodYear = r.PeriodYear,
                PeriodMonth = r.PeriodMonth,
                Label = ShamekhMonths.PeriodLabel(r.PeriodYear, r.PeriodMonth),
                Value = r.HeadlineAdjusted,
                Status = ShamekhStatusInfo.Classify(r.HeadlineAdjusted)
            })
            .ToList();

        var latest = rows.FirstOrDefault();
        var latestReport = latest is null ? null : byKey.GetValueOrDefault(ShamekhMonths.Key(latest.PeriodYear, latest.PeriodMonth));
        var (streakCount, streakStatus) = ComputeStreak(byKey, latestReport);

        return new ShamekhOverview
        {
            Rows = rows,
            Points = points,
            Window = window,
            TotalMonths = all.Count,
            Latest = latest,
            WorseCount = points.Count(p => p.Status == ShamekhStatus.Worse),
            UnchangedCount = points.Count(p => p.Status == ShamekhStatus.Unchanged),
            BetterCount = points.Count(p => p.Status == ShamekhStatus.Better),
            StreakCount = streakCount,
            StreakStatus = streakStatus,
            LastDelta = latest?.Delta,
            ComparedToLabel = latest?.PreviousLabel
        };
    }

    private static (int Count, ShamekhStatus? Status) ComputeStreak(
        Dictionary<int, ShamekhReport> byKey, ShamekhReport? latest)
    {
        if (latest is null)
            return (0, null);

        var status = ShamekhStatusInfo.Classify(latest.HeadlineAdjusted);
        if (status == ShamekhStatus.Unchanged)
            return (0, null);

        var count = 0;
        var (year, month) = (latest.PeriodYear, latest.PeriodMonth);

        while (byKey.TryGetValue(ShamekhMonths.Key(year, month), out var report) &&
               ShamekhStatusInfo.Classify(report.HeadlineAdjusted) == status)
        {
            count++;
            (year, month) = ShamekhMonths.Previous(year, month);
        }

        return (count, status);
    }
}

/// <summary>نمایش اعداد شامخ با ارقام فارسی و جداکنندهٔ اعشار فارسی.</summary>
public static class ShamekhFormat
{
    public static string Number(decimal value) =>
        FaDigits.Digits(value.ToString("0.##", CultureInfo.InvariantCulture)).Replace('.', '٫');

    public static string Delta(decimal value)
    {
        var sign = value > 0 ? "+" : value < 0 ? "-" : "";
        return sign + Number(Math.Abs(value));
    }
}
