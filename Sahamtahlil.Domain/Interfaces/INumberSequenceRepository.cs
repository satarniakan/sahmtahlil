using Sahamtahlil.Domain.Entities;

namespace Sahamtahlil.Domain.Interfaces;

public interface INumberSequenceRepository
{
    Task<NumberSequence?> GetAsync(string name);

    Task AddAsync(NumberSequence sequence);
}
