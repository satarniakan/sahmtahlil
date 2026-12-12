using Sahamtahlil.Domain.Exceptions;
using Sahamtahlil.Domain.Interfaces;
using Sahamtahlil.Host.Financials.Data;
using Sahamtahlil.Host.Financials.Entities;

namespace Sahamtahlil.Host.Financials.Services;

public sealed class FigureEntry
{
    public FinancialItem Item { get; init; }
    public string Title { get; init; } = "";
    public string Section { get; init; } = "";
    public decimal? Value { get; set; }
}

public sealed class ReportFormModel
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = "";
    public PeriodType PeriodType { get; set; } = PeriodType.Monthly;
    public int PeriodYear { get; set; }
    public int PeriodMonth { get; set; }
    public AnalysisBasis Basis { get; set; } = AnalysisBasis.Consolidated;
    public string? Note { get; set; }

    public string? AttachmentFileName { get; set; }
    public string? AttachmentStorageId { get; set; }
    public string? AttachmentOwnerId { get; set; }

    public List<FigureEntry> Consolidated { get; set; } = new();
    public List<FigureEntry> Separate { get; set; } = new();

    public string? AttachmentUrl => AttachmentStorageId is null
        ? null
        : $"/files/{AttachmentOwnerId}/reports/{AttachmentStorageId}";

    public static List<FigureEntry> EmptyEntries() =>
        FinancialItems.All.Select(i => new FigureEntry { Item = i.Item, Title = i.Title, Section = i.Section }).ToList();
}

public sealed class ReportListRow
{
    public int Id { get; init; }
    public string PeriodLabel { get; init; } = "";
    public string TypeTitle { get; init; } = "";
    public decimal? NetProfit { get; init; }
    public string? AttachmentFileName { get; init; }
    public string? AttachmentUrl { get; init; }
    public int FigureCount { get; init; }
}

public sealed class ReportService
{
    private const string AttachmentFileType = "reports";
    private static readonly string[] AllowedExtensions = [".pdf", ".xls", ".xlsx"];

    private readonly IFinancialsUnitOfWork _uow;
    private readonly IFileStorage _fileStorage;
    private readonly ICurrentUser _currentUser;

    public ReportService(IFinancialsUnitOfWork uow, IFileStorage fileStorage, ICurrentUser currentUser)
    {
        _uow = uow;
        _fileStorage = fileStorage;
        _currentUser = currentUser;
    }

    public async Task<List<ReportListRow>> GetRowsAsync(int companyId)
    {
        var reports = await _uow.Reports.GetByCompanyAsync(companyId);
        if (reports.Count == 0)
            return [];

        var figures = await _uow.Reports.GetFiguresAsync(reports.Select(r => r.Id).ToList());

        return reports.Select(r =>
        {
            var own = figures.Where(f => f.PeriodReportId == r.Id).ToList();
            return new ReportListRow
            {
                Id = r.Id,
                PeriodLabel = FaDigits.PeriodLabel(r.PeriodType, r.PeriodYear, r.PeriodMonth),
                TypeTitle = r.PeriodType.Title(),
                NetProfit = own.FirstOrDefault(f => f.Item == FinancialItem.NetProfit && f.IsConsolidated)?.Value,
                AttachmentFileName = r.AttachmentFileName,
                AttachmentUrl = r.AttachmentStorageId is null
                    ? null
                    : $"/files/{r.AttachmentOwnerId}/{AttachmentFileType}/{r.AttachmentStorageId}",
                FigureCount = own.Count
            };
        }).ToList();
    }

    public async Task<ReportFormModel?> GetFormAsync(int companyId, int? reportId)
    {
        var company = await _uow.Companies.GetByIdAsync(companyId);
        if (company is null)
            return null;

        if (reportId is null or 0)
        {
            var (year, month) = FaDigits.TodayJalali();
            return new ReportFormModel
            {
                CompanyId = company.Id,
                CompanyName = company.Name,
                PeriodYear = year,
                PeriodMonth = month,
                Consolidated = ReportFormModel.EmptyEntries(),
                Separate = ReportFormModel.EmptyEntries()
            };
        }

        var report = await _uow.Reports.GetWithFiguresAsync(reportId.Value);
        if (report is null || report.CompanyId != companyId)
            return null;

        var form = new ReportFormModel
        {
            Id = report.Id,
            CompanyId = company.Id,
            CompanyName = company.Name,
            PeriodType = report.PeriodType,
            PeriodYear = report.PeriodYear,
            PeriodMonth = report.PeriodMonth,
            Basis = report.AnalysisBasis,
            Note = report.Note,
            AttachmentFileName = report.AttachmentFileName,
            AttachmentStorageId = report.AttachmentStorageId,
            AttachmentOwnerId = report.AttachmentOwnerId,
            Consolidated = ReportFormModel.EmptyEntries(),
            Separate = ReportFormModel.EmptyEntries()
        };

        foreach (var figure in report.Figures)
        {
            var bucket = figure.IsConsolidated ? form.Consolidated : form.Separate;
            var entry = bucket.FirstOrDefault(e => e.Item == figure.Item);
            if (entry is not null)
                entry.Value = figure.Value;
        }

        return form;
    }

    public async Task<int> SaveAsync(ReportFormModel form, Stream? attachment, string? attachmentFileName, string? contentType)
    {
        if (form.PeriodYear is < 1300 or > 1500)
            throw new BusinessRuleException("سال دوره باید یک سال جلالی معتبر (۱۳۰۰ تا ۱۵۰۰) باشد.");

        if (!form.PeriodType.ValidEndMonths().Contains(form.PeriodMonth))
            throw new BusinessRuleException($"برای دورهٔ {form.PeriodType.Title()} ماه پایان باید یکی از {string.Join("، ", form.PeriodType.ValidEndMonths())} باشد.");

        var company = await _uow.Companies.GetByIdAsync(form.CompanyId)
            ?? throw new BusinessRuleException("شرکت موردنظر پیدا نشد.");

        var duplicate = await _uow.Reports.FindDuplicateAsync(
            form.CompanyId, form.PeriodType, form.PeriodYear, form.PeriodMonth, form.Id == 0 ? null : form.Id);
        if (duplicate is not null)
            throw new BusinessRuleException("برای این شرکت در همین دوره و با همین نوع گزارش، قبلاً رکوردی ثبت شده است.");

        var entries = form.Consolidated.Select(e => (e.Item, Consolidated: true, e.Value))
            .Concat(form.Separate.Select(e => (e.Item, Consolidated: false, e.Value)))
            .Where(e => e.Value.HasValue)
            .ToList();

        if (entries.Count == 0)
            throw new BusinessRuleException("حداقل یک قلم مالی را وارد کنید.");

        string? newStorageId = null;
        if (attachment is not null && !string.IsNullOrWhiteSpace(attachmentFileName))
        {
            var extension = Path.GetExtension(attachmentFileName).ToLowerInvariant();
            if (!AllowedExtensions.Contains(extension))
                throw new BusinessRuleException("فایل پیوست باید PDF یا اکسل (xls/xlsx) باشد.");

            var userId = _currentUser.UserId
                ?? throw new BusinessRuleException("کاربر جاری شناسایی نشد.");
            newStorageId = await _fileStorage.SaveAsync(userId, AttachmentFileType, attachment, attachmentFileName);
        }

        string? oldStorageId = null;
        string? oldOwnerId = null;
        var reportId = form.Id;

        try
        {
            await _uow.ExecuteInTransactionAsync(async () =>
            {
                PeriodReport report;
                if (form.Id == 0)
                {
                    report = new PeriodReport { CompanyId = company.Id };
                    await _uow.Reports.AddAsync(report);
                }
                else
                {
                    report = await _uow.Reports.GetWithFiguresAsync(form.Id)
                        ?? throw new BusinessRuleException("گزارش موردنظر پیدا نشد.");
                    oldStorageId = report.AttachmentStorageId;
                    oldOwnerId = report.AttachmentOwnerId;
                }

                report.PeriodType = form.PeriodType;
                report.PeriodYear = form.PeriodYear;
                report.PeriodMonth = form.PeriodMonth;
                report.AnalysisBasis = form.Basis;
                report.Note = string.IsNullOrWhiteSpace(form.Note) ? null : form.Note.Trim();

                if (newStorageId is not null)
                {
                    report.AttachmentStorageId = newStorageId;
                    report.AttachmentOwnerId = _currentUser.UserId;
                    report.AttachmentFileName = attachmentFileName;
                }

                await _uow.CompleteAsync(); // برای گزارش جدید، شناسه اینجا ساخته می‌شود

                await _uow.Reports.RemoveFiguresAsync(report.Id);
                await _uow.Reports.AddFiguresAsync(entries.Select(e => new PeriodFigure
                {
                    PeriodReportId = report.Id,
                    Item = e.Item,
                    IsConsolidated = e.Consolidated,
                    Value = e.Value!.Value
                }));
                await _uow.CompleteAsync();

                reportId = report.Id;
            });
        }
        catch
        {
            if (newStorageId is not null)
                await TryDeleteFileAsync(_currentUser.UserId, newStorageId);
            throw;
        }

        if (oldStorageId is not null && oldStorageId != newStorageId)
            await TryDeleteFileAsync(oldOwnerId, oldStorageId);

        return reportId;
    }

    public async Task DeleteAsync(int reportId)
    {
        var report = await _uow.Reports.GetByIdAsync(reportId)
            ?? throw new BusinessRuleException("گزارش موردنظر پیدا نشد.");

        await _uow.Reports.DeleteAsync(report);
        await _uow.CompleteAsync();

        if (report.AttachmentStorageId is not null)
            await TryDeleteFileAsync(report.AttachmentOwnerId, report.AttachmentStorageId);
    }

    private async Task TryDeleteFileAsync(string? ownerId, string storageId)
    {
        if (ownerId is null)
            return;
        try
        {
            await _fileStorage.DeleteAsync(ownerId, AttachmentFileType, storageId);
        }
        catch
        {
            // پاک‌شدن فایل قدیمی نباید نتیجهٔ ذخیرهٔ موفق گزارش را خراب کند
        }
    }
}
