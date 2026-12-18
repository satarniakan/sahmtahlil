using Microsoft.Extensions.DependencyInjection;
using Sahamtahlil.Domain.Interfaces;
using Sahamtahlil.Infrastructure.Data;
using Sahamtahlil.Infrastructure.Repositories;

namespace Sahamtahlil.Host.Financials.Data;

public interface IFinancialsUnitOfWork : ISahamtahlilUnitOfWork
{
    ICompanyRepository Companies { get; }
    IPeriodReportRepository Reports { get; }
    IPeriodActivityRepository Activities { get; }
    IShamekhRepository Shamekh { get; }
    IBopYearRepository BopYears { get; }
    IInflationYearRepository InflationYears { get; }
    ILiquidityMonthRepository LiquidityMonths { get; }
}

public sealed class FinancialsUnitOfWork : SahamtahlilUnitOfWork, IFinancialsUnitOfWork
{
    public FinancialsUnitOfWork(SahamtahlilDbContext context, IServiceProvider services)
        : base(context, services)
    {
        Companies = services.GetRequiredService<ICompanyRepository>();
        Reports = services.GetRequiredService<IPeriodReportRepository>();
        Activities = services.GetRequiredService<IPeriodActivityRepository>();
        Shamekh = services.GetRequiredService<IShamekhRepository>();
        BopYears = services.GetRequiredService<IBopYearRepository>();
        InflationYears = services.GetRequiredService<IInflationYearRepository>();
        LiquidityMonths = services.GetRequiredService<ILiquidityMonthRepository>();
    }

    public ICompanyRepository Companies { get; }
    public IPeriodReportRepository Reports { get; }
    public IPeriodActivityRepository Activities { get; }
    public IShamekhRepository Shamekh { get; }
    public IBopYearRepository BopYears { get; }
    public IInflationYearRepository InflationYears { get; }
    public ILiquidityMonthRepository LiquidityMonths { get; }
}
