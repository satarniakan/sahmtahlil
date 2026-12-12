using Sahamtahlil.Domain.Common;

namespace Sahamtahlil.Host.Financials.Entities;

/// <summary>مبنای تحلیل: صورت‌های تلفیقی یا غیرتلفیقی.</summary>
public enum AnalysisBasis
{
    Consolidated = 1,
    Separate = 2
}

/// <summary>
/// یک گزارش دوره‌ای شرکت (ماهانه/سه‌ماهه/...). تاریخ دوره به تقویم جلالی است:
/// <see cref="PeriodYear"/> سال مالی و <see cref="PeriodMonth"/> ماه پایان دوره (۱ تا ۱۲).
/// </summary>
public class PeriodReport : AuditableEntity
{
    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    public PeriodType PeriodType { get; set; }
    public int PeriodYear { get; set; }
    public int PeriodMonth { get; set; }
    public AnalysisBasis AnalysisBasis { get; set; } = AnalysisBasis.Consolidated;

    public string? AttachmentStorageId { get; set; }
    public string? AttachmentOwnerId { get; set; }
    public string? AttachmentFileName { get; set; }
    public string? Note { get; set; }

    public ICollection<PeriodFigure> Figures { get; set; } = new List<PeriodFigure>();
}
