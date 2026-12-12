using Sahamtahlil.Domain.Common;

namespace Sahamtahlil.Host.Financials.Entities;

/// <summary>شرکت بورسی که گزارش‌های دوره‌ای برایش ثبت می‌شود.</summary>
public class Company : AuditableEntity
{
    public string Name { get; set; } = string.Empty;
    public string Symbol { get; set; } = string.Empty;
    public string? Industry { get; set; }
    public CompanyProfile Profile { get; set; } = CompanyProfile.Production;

    public ICollection<PeriodReport> Reports { get; set; } = new List<PeriodReport>();
    public ICollection<PeriodActivity> Activities { get; set; } = new List<PeriodActivity>();
}
