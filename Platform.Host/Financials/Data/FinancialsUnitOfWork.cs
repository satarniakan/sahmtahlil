using Microsoft.Extensions.DependencyInjection;
using Platform.Domain.Interfaces;
using Platform.Infrastructure.Data;
using Platform.Infrastructure.Repositories;

namespace Platform.Host.Financials.Data;

public interface IFinancialsUnitOfWork : IPlatformUnitOfWork
{
    ICompanyRepository Companies { get; }
    IPeriodReportRepository Reports { get; }
    IPeriodActivityRepository Activities { get; }
}

public sealed class FinancialsUnitOfWork : PlatformUnitOfWork, IFinancialsUnitOfWork
{
    public FinancialsUnitOfWork(PlatformDbContext context, IServiceProvider services)
        : base(context, services)
    {
        Companies = services.GetRequiredService<ICompanyRepository>();
        Reports = services.GetRequiredService<IPeriodReportRepository>();
        Activities = services.GetRequiredService<IPeriodActivityRepository>();
    }

    public ICompanyRepository Companies { get; }
    public IPeriodReportRepository Reports { get; }
    public IPeriodActivityRepository Activities { get; }
}
