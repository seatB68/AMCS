using AMCS.Infrastructure.Data;
using AMCS.Infrastructure.Domain.Entities;
using AMCS.Infrastructure.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AMCS.Infrastructure.Repositories;

public sealed class JobOfferRepository : IJobOfferRepository
{
    private readonly MarketplaceDbContext _db;

    public JobOfferRepository(MarketplaceDbContext db) => _db = db;

    public async Task<JobOffer?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _db.JobOffers
            .AsNoTracking()
            .Include(o => o.Job)
            .Include(o => o.Contractor)
            .FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task<IReadOnlyList<JobOffer>> GetByJobIdAsync(Guid jobId, CancellationToken ct = default)
    {
        var offers = await _db.JobOffers
            .AsNoTracking()
            .Include(o => o.Contractor)
            .Where(o => o.JobId == jobId)
            .ToListAsync(ct);
        return offers.OrderBy(o => o.Price).ToList();
    }

    public async Task<JobOffer> CreateAsync(JobOffer offer, CancellationToken ct = default)
    {
        _db.JobOffers.Add(offer);
        await _db.SaveChangesAsync(ct);
        return offer;
    }

    public async Task<JobOffer?> UpdateAsync(JobOffer offer, CancellationToken ct = default)
    {
        var existing = await _db.JobOffers.FindAsync([offer.Id], ct);
        if (existing is null) return null;

        _db.Entry(existing).CurrentValues.SetValues(offer);
        await _db.SaveChangesAsync(ct);
        return existing;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var offer = await _db.JobOffers.FindAsync([id], ct);
        if (offer is null) return false;
        _db.JobOffers.Remove(offer);
        await _db.SaveChangesAsync(ct);
        return true;
    }
}
