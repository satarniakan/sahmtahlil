using Microsoft.EntityFrameworkCore;
using Sahamtahlil.Host.Financials.Entities;
using Sahamtahlil.Infrastructure.Data;

namespace Sahamtahlil.Host.Financials.Data;

public interface IBopYearRepository
{
    Task AddAsync(BopYear row);
    Task<BopYear?> GetByIdAsync(int id);
    Task<List<BopYear>> GetAllAsync();
    Task<BopYear?> FindByYearAsync(int year, int? excludeId = null);
    Task DeleteAsync(BopYear row);
}

public sealed class BopYearRepository : IBopYearRepository
{
    private readonly SahamtahlilDbContext _context;

    public BopYearRepository(SahamtahlilDbContext context) => _context = context;

    public async Task AddAsync(BopYear row) => await _context.Set<BopYear>().AddAsync(row);

    public Task<BopYear?> GetByIdAsync(int id) =>
        _context.Set<BopYear>().FirstOrDefaultAsync(r => r.Id == id);

    public Task<List<BopYear>> GetAllAsync() =>
        _context.Set<BopYear>()
            .AsNoTracking()
            .OrderBy(r => r.Year)
            .ToListAsync();

    public Task<BopYear?> FindByYearAsync(int year, int? excludeId = null) =>
        _context.Set<BopYear>()
            .Where(r => r.Year == year && (excludeId == null || r.Id != excludeId))
            .FirstOrDefaultAsync();

    public Task DeleteAsync(BopYear row)
    {
        _context.Set<BopYear>().Remove(row);
        return Task.CompletedTask;
    }
}
