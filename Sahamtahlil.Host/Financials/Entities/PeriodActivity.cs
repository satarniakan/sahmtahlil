using Sahamtahlil.Domain.Common;

namespace Sahamtahlil.Host.Financials.Entities;

/// <summary>
/// گزارش فعالیت ماهانهٔ شرکت (مبلغ فروش به میلیون ریال). جدا از گزارش‌های دوره‌ای نگهداری می‌شود
/// چون هیچ قلم مشترکی با صورت‌های مالی ندارد؛ هر رکورد یک ماه و چند قلم محصول دارد.
/// </summary>
public class PeriodActivity : AuditableEntity
{
    public int CompanyId { get; set; }
    public Company Company { get; set; } = null!;

    public int PeriodYear { get; set; }
    public int PeriodMonth { get; set; }

    public string? SourceUrl { get; set; }
    public string? Note { get; set; }

    public ICollection<ActivityLine> Lines { get; set; } = new List<ActivityLine>();
}

/// <summary>یک قلم محصول در گزارش فعالیت ماهانه.</summary>
public class ActivityLine : AuditableEntity
{
    public int PeriodActivityId { get; set; }
    public PeriodActivity PeriodActivity { get; set; } = null!;

    public int SortOrder { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string? Section { get; set; }
    public string? Unit { get; set; }

    public decimal? ProductionQty { get; set; }
    public decimal? SalesQty { get; set; }
    public decimal? SalesPrice { get; set; }
    public decimal? SalesAmount { get; set; }
}
