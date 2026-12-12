using Microsoft.EntityFrameworkCore;
using Sahamtahlil.Domain.Entities;
using Sahamtahlil.Domain.Interfaces;
using Sahamtahlil.Infrastructure.Data;

namespace Sahamtahlil.Infrastructure.Repositories;

public class NumberSequenceRepository : INumberSequenceRepository
{
    private readonly SahamtahlilDbContext _context;

    public NumberSequenceRepository(SahamtahlilDbContext context) => _context = context;

    public Task<NumberSequence?> GetAsync(string name) =>
        _context.NumberSequences.FirstOrDefaultAsync(s => s.Name == name);

    public async Task AddAsync(NumberSequence sequence)
    {
        await _context.NumberSequences.AddAsync(sequence);
    }
}
