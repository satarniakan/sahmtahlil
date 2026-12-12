using Microsoft.EntityFrameworkCore;
using Sahamtahlil.Host.Financials.Entities;
using Sahamtahlil.Infrastructure.Data;

namespace Sahamtahlil.Host.Financials.Data;

public interface IPeriodReportRepository
{
    Task AddAsync(PeriodReport report);
    Task<PeriodReport?> GetByIdAsync(int id);
    Task<PeriodReport?> GetWithFiguresAsync(int id);
    Task<List<PeriodReport>> GetByCompanyAsync(int companyId);
    Task<List<PeriodFigure>> GetFiguresAsync(IReadOnlyCollection<int> reportIds);
    Task<PeriodReport?> FindDuplicateAsync(int companyId, PeriodType type, int year, int month, int? excludeId = null);
    Task RemoveFiguresAsync(int reportId);
    Task AddFiguresAsync(IEnumerable<PeriodFigure> figures);
    Task DeleteAsync(PeriodReport report);
}

public sealed class PeriodReportRepository : IPeriodReportRepository
{
    private readonly SahamtahlilDbContext _context;

    public PeriodReportRepository(SahamtahlilDbContext context) => _context = context;

    public async Task AddAsync(PeriodReport report) => await _context.Set<PeriodReport>().AddAsync(report);

    public Task<PeriodReport?> GetByIdAsync(int id) =>
        _context.Set<PeriodReport>().FirstOrDefaultAsync(r => r.Id == id);

    public Task<PeriodReport?> GetWithFiguresAsync(int id) =>
        _context.Set<PeriodReport>()
            .Include(r => r.Figures)
            .FirstOrDefaultAsync(r => r.Id == id);

    public Task<List<PeriodReport>> GetByCompanyAsync(int companyId) =>
        _context.Set<PeriodReport>()
            .AsNoTracking()
            .Where(r => r.CompanyId == companyId)
            .OrderByDescending(r => r.PeriodYear)
            .ThenByDescending(r => r.PeriodMonth)
            .ThenByDescending(r => (int)r.PeriodType)
            .ToListAsync();

    public Task<List<PeriodFigure>> GetFiguresAsync(IReadOnlyCollection<int> reportIds) =>
        _context.Set<PeriodFigure>()
            .AsNoTracking()
            .Where(f => reportIds.Contains(f.PeriodReportId))
            .ToListAsync();

    public Task<PeriodReport?> FindDuplicateAsync(int companyId, PeriodType type, int year, int month, int? excludeId = null) =>
        _context.Set<PeriodReport>()
            .Where(r => r.CompanyId == companyId
                        && r.PeriodType == type
                        && r.PeriodYear == year
                        && r.PeriodMonth == month
                        && (excludeId == null || r.Id != excludeId))
            .FirstOrDefaultAsync();

    public Task RemoveFiguresAsync(int reportId) =>
        _context.Set<PeriodFigure>().Where(f => f.PeriodReportId == reportId).ExecuteDeleteAsync();

    public Task AddFiguresAsync(IEnumerable<PeriodFigure> figures) =>
        _context.Set<PeriodFigure>().AddRangeAsync(figures);

    public Task DeleteAsync(PeriodReport report)
    {
        _context.Set<PeriodReport>().Remove(report);
        return Task.CompletedTask;
    }
}
