using AMCS.Infrastructure.Data;
using AMCS.Infrastructure.Domain.Entities;
using AMCS.Infrastructure.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AMCS.Infrastructure.Repositories;

public sealed class ContractorRepository : IContractorRepository
{
    private readonly MarketplaceDbContext _db;

    public ContractorRepository(MarketplaceDbContext db) => _db = db;

    public async Task<Contractor?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _db.Contractors.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<Contractor>> SearchAsync(Guid? id = null, string? nameContains = null, int skip = 0, int take = 50, CancellationToken ct = default)
    {
        var query = _db.Contractors.AsNoTracking();

        if (id.HasValue)
            query = query.Where(c => c.Id == id.Value);

        if (!string.IsNullOrWhiteSpace(nameContains))
        {
            var searchTerm = nameContains.Trim();
            var pattern = $"%{searchTerm}%";
            query = query.Where(c => EF.Functions.Like(c.Name, pattern));
        }

        return await query
            .OrderBy(c => c.Name)
            .Skip(skip)
            .Take(Math.Min(take, 100))
            .ToListAsync(ct);
    }

    public async Task<Contractor> CreateAsync(Contractor contractor, CancellationToken ct = default)
    {
        if (contractor.Id == default)
            contractor.Id = Guid.NewGuid();
        _db.Contractors.Add(contractor);
        await _db.SaveChangesAsync(ct);
        return contractor;
    }
}
