using Microsoft.EntityFrameworkCore;
using Sahamtahlil.Domain.Queries;
using Sahamtahlil.Host.Financials.Entities;
using Sahamtahlil.Infrastructure.Data;

namespace Sahamtahlil.Host.Financials.Data;

public interface ICompanyRepository
{
    Task AddAsync(Company company);
    Task<Company?> GetByIdAsync(int id);
    Task<Company?> FindBySymbolAsync(string symbol, int? excludeId = null);
    Task<(List<Company> Items, int TotalCount)> GetPagedAsync(string? search, int page, int pageSize);
    Task<bool> HasReportsAsync(int companyId);
    Task DeleteAsync(Company company);
}

public sealed class CompanyRepository : ICompanyRepository
{
    private readonly SahamtahlilDbContext _context;

    public CompanyRepository(SahamtahlilDbContext context) => _context = context;

    public async Task AddAsync(Company company) => await _context.Set<Company>().AddAsync(company);

    public Task<Company?> GetByIdAsync(int id) =>
        _context.Set<Company>().FirstOrDefaultAsync(c => c.Id == id);

    public Task<Company?> FindBySymbolAsync(string symbol, int? excludeId = null) =>
        _context.Set<Company>()
            .Where(c => c.Symbol == symbol && (excludeId == null || c.Id != excludeId))
            .FirstOrDefaultAsync();

    public async Task<(List<Company> Items, int TotalCount)> GetPagedAsync(string? search, int page, int pageSize)
    {
        var query = _context.Set<Company>().AsNoTracking();

        var term = PersianSearch.Normalize(search);
        if (term.Length > 0)
        {
            query = query.Where(PersianSearch.ContainsNormalized<Company>(
                term, c => c.Name, c => c.Symbol, c => c.Industry!));
        }

        var total = await query.CountAsync();
        var items = await query
            .Include(c => c.Reports)
            .OrderBy(c => c.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, total);
    }

    public Task<bool> HasReportsAsync(int companyId) =>
        _context.Set<PeriodReport>().AnyAsync(r => r.CompanyId == companyId);

    public Task DeleteAsync(Company company)
    {
        _context.Set<Company>().Remove(company);
        return Task.CompletedTask;
    }
}
