using Sahamtahlil.Domain.Exceptions;
using Sahamtahlil.Domain.Interfaces;
using Sahamtahlil.Host.Financials.Data;
using Sahamtahlil.Host.Financials.Entities;

namespace Sahamtahlil.Host.Financials.Services;

public sealed class ActivityLineEntry
{
    public string ProductName { get; set; } = "";
    public string? Section { get; set; }
    public string? Unit { get; set; }
    public decimal? ProductionQty { get; set; }
    public decimal? SalesQty { get; set; }
    public decimal? SalesPrice { get; set; }
    public decimal? SalesAmount { get; set; }
}

public sealed class ActivityFormModel
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = "";
    public int PeriodYear { get; set; }
    public int PeriodMonth { get; set; }
    public string? SourceUrl { get; set; }
    public string? Note { get; set; }
    public List<ActivityLineEntry> Lines { get; set; } = new();
}

public sealed class ActivityListRow
{
    public int Id { get; init; }
    public int PeriodYear { get; init; }
    public int PeriodMonth { get; init; }
    public string PeriodLabel { get; init; } = "";
    public int ProductCount { get; init; }
    public decimal TotalSales { get; init; }
    public string? SourceUrl { get; init; }
    public bool FromExcel { get; init; }
}

public sealed class ActivityService
{
    private readonly IFinancialsUnitOfWork _uow;

    public ActivityService(IFinancialsUnitOfWork uow) => _uow = uow;

    public async Task<List<ActivityListRow>> GetRowsAsync(int companyId)
    {
        var activities = await _uow.Activities.GetByCompanyAsync(companyId);
        if (activities.Count == 0)
            return [];

        var lines = await _uow.Activities.GetLinesAsync(activities.Select(a => a.Id).ToList());

        return activities.Select(a =>
        {
            var own = lines.Where(l => l.PeriodActivityId == a.Id).ToList();
            return new ActivityListRow
            {
                Id = a.Id,
                PeriodYear = a.PeriodYear,
                PeriodMonth = a.PeriodMonth,
                PeriodLabel = FaDigits.PeriodLabel(PeriodType.Monthly, a.PeriodYear, a.PeriodMonth),
                ProductCount = own.Count,
                TotalSales = own.Sum(l => l.SalesAmount ?? 0),
                SourceUrl = a.SourceUrl,
                FromExcel = a.SourceUrl is null &&
                            a.Note?.StartsWith("بارگذاری فایل اکسل", StringComparison.Ordinal) == true
            };
        }).ToList();
    }

    public async Task<ActivityFormModel?> GetFormAsync(int companyId, int? activityId)
    {
        var company = await _uow.Companies.GetByIdAsync(companyId);
        if (company is null)
            return null;

        if (activityId is null or 0)
        {
            var (year, month) = FaDigits.TodayJalali();
            return new ActivityFormModel
            {
                CompanyId = company.Id,
                CompanyName = company.Name,
                PeriodYear = year,
                PeriodMonth = month,
                Lines = [new ActivityLineEntry()]
            };
        }

        var activity = await _uow.Activities.GetWithLinesAsync(activityId.Value);
        if (activity is null || activity.CompanyId != companyId)
            return null;

        return new ActivityFormModel
        {
            Id = activity.Id,
            CompanyId = company.Id,
            CompanyName = company.Name,
            PeriodYear = activity.PeriodYear,
            PeriodMonth = activity.PeriodMonth,
            SourceUrl = activity.SourceUrl,
            Note = activity.Note,
            Lines = activity.Lines
                .OrderBy(l => l.SortOrder)
                .Select(l => new ActivityLineEntry
                {
                    ProductName = l.ProductName,
                    Section = l.Section,
                    Unit = l.Unit,
                    ProductionQty = l.ProductionQty,
                    SalesQty = l.SalesQty,
                    SalesPrice = l.SalesPrice,
                    SalesAmount = l.SalesAmount
                })
                .ToList()
        };
    }

    public async Task<int> SaveAsync(ActivityFormModel form)
    {
        if (form.PeriodYear is < 1300 or > 1500)
            throw new BusinessRuleException("سال دوره باید یک سال جلالی معتبر (۱۳۰۰ تا ۱۵۰۰) باشد.");

        if (form.PeriodMonth is < 1 or > 12)
            throw new BusinessRuleException("ماه دوره باید بین ۱ تا ۱۲ باشد.");

        var company = await _uow.Companies.GetByIdAsync(form.CompanyId)
            ?? throw new BusinessRuleException("شرکت موردنظر پیدا نشد.");

        var duplicate = await _uow.Activities.FindDuplicateAsync(
            form.CompanyId, form.PeriodYear, form.PeriodMonth, form.Id == 0 ? null : form.Id);
        if (duplicate is not null)
            throw new BusinessRuleException("برای این شرکت در همین ماه قبلاً گزارش فعالیت ثبت شده است.");

        var entries = form.Lines
            .Select((line, index) => (Line: line, Index: index))
            .Where(x => !string.IsNullOrWhiteSpace(x.Line.ProductName))
            .Select(x => (x.Line, x.Index))
            .Where(x => x.Line.SalesAmount is not null || x.Line.SalesQty is not null || x.Line.ProductionQty is not null)
            .ToList();

        if (entries.Count == 0)
            throw new BusinessRuleException("حداقل یک محصول با مقدار فروش یا تولید وارد کنید.");

        var activityId = form.Id;

        await _uow.ExecuteInTransactionAsync(async () =>
        {
            PeriodActivity activity;
            if (form.Id == 0)
            {
                activity = new PeriodActivity { CompanyId = company.Id };
                await _uow.Activities.AddAsync(activity);
            }
            else
            {
                activity = await _uow.Activities.GetWithLinesAsync(form.Id)
                    ?? throw new BusinessRuleException("گزارش فعالیت موردنظر پیدا نشد.");
            }

            activity.PeriodYear = form.PeriodYear;
            activity.PeriodMonth = form.PeriodMonth;
            activity.SourceUrl = string.IsNullOrWhiteSpace(form.SourceUrl) ? null : form.SourceUrl.Trim();
            activity.Note = string.IsNullOrWhiteSpace(form.Note) ? null : form.Note.Trim();

            await _uow.CompleteAsync();

            await _uow.Activities.RemoveLinesAsync(activity.Id);
            await _uow.Activities.AddLinesAsync(entries.Select(x => new ActivityLine
            {
                PeriodActivityId = activity.Id,
                SortOrder = x.Index,
                ProductName = x.Line.ProductName.Trim(),
                Section = string.IsNullOrWhiteSpace(x.Line.Section) ? null : x.Line.Section.Trim(),
                Unit = string.IsNullOrWhiteSpace(x.Line.Unit) ? null : x.Line.Unit.Trim(),
                ProductionQty = x.Line.ProductionQty,
                SalesQty = x.Line.SalesQty,
                SalesPrice = x.Line.SalesPrice,
                SalesAmount = x.Line.SalesAmount
            }));
            await _uow.CompleteAsync();

            activityId = activity.Id;
        });

        return activityId;
    }

    public async Task DeleteAsync(int activityId)
    {
        var activity = await _uow.Activities.GetByIdAsync(activityId)
            ?? throw new BusinessRuleException("گزارش فعالیت موردنظر پیدا نشد.");

        await _uow.Activities.DeleteAsync(activity);
        await _uow.CompleteAsync();
    }
}
