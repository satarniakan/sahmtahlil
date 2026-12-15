using Microsoft.EntityFrameworkCore;
using Sahamtahlil.Host.Financials.Entities;
using Sahamtahlil.Infrastructure.Data;

namespace Sahamtahlil.Host.Financials.Data;

public interface IInflationYearRepository
{
    Task AddAsync(InflationYear row);
    Task<InflationYear?> GetByIdAsync(int id);
    Task<List<InflationYear>> GetAllAsync();
    Task<InflationYear?> FindByYearAsync(int year, int? excludeId = null);
    Task DeleteAsync(InflationYear row);
}

public sealed class InflationYearRepository : IInflationYearRepository
{
    private readonly SahamtahlilDbContext _context;

    public InflationYearRepository(SahamtahlilDbContext context) => _context = context;

    public async Task AddAsync(InflationYear row) => await _context.Set<InflationYear>().AddAsync(row);

    public Task<InflationYear?> GetByIdAsync(int id) =>
        _context.Set<InflationYear>().FirstOrDefaultAsync(r => r.Id == id);

    public Task<List<InflationYear>> GetAllAsync() =>
        _context.Set<InflationYear>()
            .AsNoTracking()
            .OrderBy(r => r.Year)
            .ToListAsync();

    public Task<InflationYear?> FindByYearAsync(int year, int? excludeId = null) =>
        _context.Set<InflationYear>()
            .Where(r => r.Year == year && (excludeId == null || r.Id != excludeId))
            .FirstOrDefaultAsync();

    public Task DeleteAsync(InflationYear row)
    {
        _context.Set<InflationYear>().Remove(row);
        return Task.CompletedTask;
    }
}
