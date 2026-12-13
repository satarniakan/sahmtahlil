using Microsoft.EntityFrameworkCore;
using Sahamtahlil.Host.Financials.Entities;
using Sahamtahlil.Infrastructure.Data;

namespace Sahamtahlil.Host.Financials.Data;

public interface IShamekhRepository
{
    Task AddAsync(ShamekhReport report);
    void Detach(ShamekhReport report);
    Task<ShamekhReport?> GetByIdAsync(int id);
    Task<List<ShamekhReport>> GetAllAsync();
    Task<ShamekhReport?> FindDuplicateAsync(int year, int month, int? excludeId = null);
    Task DeleteAsync(ShamekhReport report);
}

public sealed class ShamekhRepository : IShamekhRepository
{
    private readonly SahamtahlilDbContext _context;

    public ShamekhRepository(SahamtahlilDbContext context) => _context = context;

    public async Task AddAsync(ShamekhReport report) => await _context.Set<ShamekhReport>().AddAsync(report);

    public void Detach(ShamekhReport report) => _context.Entry(report).State = EntityState.Detached;

    public Task<ShamekhReport?> GetByIdAsync(int id) =>
        _context.Set<ShamekhReport>().FirstOrDefaultAsync(r => r.Id == id);

    public Task<List<ShamekhReport>> GetAllAsync() =>
        _context.Set<ShamekhReport>()
            .AsNoTracking()
            .OrderByDescending(r => r.PeriodYear)
            .ThenByDescending(r => r.PeriodMonth)
            .ToListAsync();

    public Task<ShamekhReport?> FindDuplicateAsync(int year, int month, int? excludeId = null) =>
        _context.Set<ShamekhReport>()
            .Where(r => r.PeriodYear == year
                        && r.PeriodMonth == month
                        && (excludeId == null || r.Id != excludeId))
            .FirstOrDefaultAsync();

    public Task DeleteAsync(ShamekhReport report)
    {
        _context.Set<ShamekhReport>().Remove(report);
        return Task.CompletedTask;
    }
}
