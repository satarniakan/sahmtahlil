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
    }

    public ICompanyRepository Companies { get; }
    public IPeriodReportRepository Reports { get; }
    public IPeriodActivityRepository Activities { get; }
    public IShamekhRepository Shamekh { get; }
}
