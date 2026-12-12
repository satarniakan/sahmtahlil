using Sahamtahlil.Domain.Common;

namespace Sahamtahlil.Host.Financials.Entities;

/// <summary>مقدار یک قلم مالی در یک گزارش؛ به میلیون ریال.</summary>
public class PeriodFigure : AuditableEntity
{
    public int PeriodReportId { get; set; }
    public PeriodReport PeriodReport { get; set; } = null!;

    public FinancialItem Item { get; set; }
    public bool IsConsolidated { get; set; }
    public decimal Value { get; set; }
}
