using AMCS.Infrastructure.Domain.Entities;

namespace AMCS.Infrastructure.Domain.Repositories;

public interface IContractorRepository
{
    Task<Contractor?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Contractor>> SearchAsync(Guid? id = null, string? nameContains = null, int skip = 0, int take = 50, CancellationToken ct = default);
    Task<Contractor> CreateAsync(Contractor contractor, CancellationToken ct = default);
}
