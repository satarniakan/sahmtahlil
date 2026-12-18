using Microsoft.EntityFrameworkCore;
using Sahamtahlil.Host.Financials.Entities;
using Sahamtahlil.Infrastructure.Data;

namespace Sahamtahlil.Host.Financials.Data;

public interface ILiquidityMonthRepository
{
    Task<List<LiquidityMonth>> GetAllAsync();
}

public sealed class LiquidityMonthRepository : ILiquidityMonthRepository
{
    private readonly SahamtahlilDbContext _context;

    public LiquidityMonthRepository(SahamtahlilDbContext context) => _context = context;

    public Task<List<LiquidityMonth>> GetAllAsync() =>
        _context.Set<LiquidityMonth>()
            .AsNoTracking()
            .Where(r => !r.IsDeleted)
            .OrderBy(r => r.Year)
            .ThenBy(r => r.Month)
            .ToListAsync();
}
