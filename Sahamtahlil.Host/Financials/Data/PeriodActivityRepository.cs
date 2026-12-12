using Microsoft.EntityFrameworkCore;
using Sahamtahlil.Host.Financials.Entities;
using Sahamtahlil.Infrastructure.Data;

namespace Sahamtahlil.Host.Financials.Data;

public interface IPeriodActivityRepository
{
    Task AddAsync(PeriodActivity activity);
    Task<PeriodActivity?> GetByIdAsync(int id);
    Task<PeriodActivity?> GetWithLinesAsync(int id);
    Task<List<PeriodActivity>> GetByCompanyAsync(int companyId);
    Task<List<ActivityLine>> GetLinesAsync(IReadOnlyCollection<int> activityIds);
    Task<PeriodActivity?> FindDuplicateAsync(int companyId, int year, int month, int? excludeId = null);
    Task RemoveLinesAsync(int activityId);
    Task AddLinesAsync(IEnumerable<ActivityLine> lines);
    Task DeleteAsync(PeriodActivity activity);
}

public sealed class PeriodActivityRepository : IPeriodActivityRepository
{
    private readonly SahamtahlilDbContext _context;

    public PeriodActivityRepository(SahamtahlilDbContext context) => _context = context;

    public async Task AddAsync(PeriodActivity activity) => await _context.Set<PeriodActivity>().AddAsync(activity);

    public Task<PeriodActivity?> GetByIdAsync(int id) =>
        _context.Set<PeriodActivity>().FirstOrDefaultAsync(a => a.Id == id);

    public Task<PeriodActivity?> GetWithLinesAsync(int id) =>
        _context.Set<PeriodActivity>()
            .Include(a => a.Lines)
            .FirstOrDefaultAsync(a => a.Id == id);

    public Task<List<PeriodActivity>> GetByCompanyAsync(int companyId) =>
        _context.Set<PeriodActivity>()
            .AsNoTracking()
            .Where(a => a.CompanyId == companyId)
            .OrderByDescending(a => a.PeriodYear)
            .ThenByDescending(a => a.PeriodMonth)
            .ToListAsync();

    public Task<List<ActivityLine>> GetLinesAsync(IReadOnlyCollection<int> activityIds) =>
        _context.Set<ActivityLine>()
            .AsNoTracking()
            .Where(l => activityIds.Contains(l.PeriodActivityId))
            .ToListAsync();

    public Task<PeriodActivity?> FindDuplicateAsync(int companyId, int year, int month, int? excludeId = null) =>
        _context.Set<PeriodActivity>()
            .Where(a => a.CompanyId == companyId
                        && a.PeriodYear == year
                        && a.PeriodMonth == month
                        && (excludeId == null || a.Id != excludeId))
            .FirstOrDefaultAsync();

    public Task RemoveLinesAsync(int activityId) =>
        _context.Set<ActivityLine>().Where(l => l.PeriodActivityId == activityId).ExecuteDeleteAsync();

    public Task AddLinesAsync(IEnumerable<ActivityLine> lines) =>
        _context.Set<ActivityLine>().AddRangeAsync(lines);

    public Task DeleteAsync(PeriodActivity activity)
    {
        _context.Set<PeriodActivity>().Remove(activity);
        return Task.CompletedTask;
    }
}
