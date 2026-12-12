// Sahamtahlil.Infrastructure/Repositories/AuditLogRepository.cs
using Microsoft.EntityFrameworkCore;
using Sahamtahlil.Domain.Entities;
using Sahamtahlil.Domain.Interfaces;
using Sahamtahlil.Domain.Queries;
using Sahamtahlil.Infrastructure.Data;

namespace Sahamtahlil.Infrastructure.Repositories;

public class AuditLogRepository : IAuditLogRepository
{
    private readonly SahamtahlilDbContext _context;

    public AuditLogRepository(SahamtahlilDbContext context) => _context = context;

    public async Task AddAsync(AuditLog entry)
    {
        await _context.AuditLogs.AddAsync(entry);
        //await _context.SaveChangesAsync();
    }

    public async Task<IEnumerable<AuditLog>> GetRecentAsync(int count = 100) =>
        await _context.AuditLogs
            .OrderByDescending(a => a.OccurredAt)
            .Take(count)
            .ToListAsync();
    public async Task<(IEnumerable<AuditLog> Items, int TotalCount)> GetPagedAsync(int page, int pageSize, string? search = null)
    {
        var query = _context.AuditLogs.AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = PersianSearch.Normalize(search);
            if (term.Length > 0)
            {
                query = query.Where(PersianSearch.ContainsNormalized<AuditLog>(
                    term, a => a.EventType, a => a.UserEmail, a => a.Details));
            }
        }

        var totalCount = await query.CountAsync();

        var items = await query
            .OrderByDescending(a => a.OccurredAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (items, totalCount);
    }

    public Task<int> DeleteOlderThanAsync(DateTime cutoffUtc) =>
        _context.AuditLogs
            .Where(a => a.OccurredAt < cutoffUtc)
            .ExecuteDeleteAsync();
}