using AMCS.Infrastructure.Data;
using AMCS.Infrastructure.Domain.Entities;
using AMCS.Infrastructure.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AMCS.Infrastructure.Repositories;

public sealed class JobRepository : IJobRepository
{
    private readonly MarketplaceDbContext _db;

    public JobRepository(MarketplaceDbContext db) => _db = db;

    public async Task<Job?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _db.Jobs
            .AsNoTracking()
            .Include(j => j.Customer)
            .Include(j => j.JobOffers)
            .Include(j => j.AcceptedOffer)
            .FirstOrDefaultAsync(j => j.Id == id, ct);

    public async Task<IReadOnlyList<Job>> GetAllAsync(int skip = 0, int take = 50, CancellationToken ct = default) =>
        await _db.Jobs
            .AsNoTracking()
            .Include(j => j.Customer)
            .OrderByDescending(j => j.DueDate)
            .Skip(skip)
            .Take(Math.Min(take, 100))
            .ToListAsync(ct);

    public async Task<Job> CreateAsync(Job job, CancellationToken ct = default)
    {
        _db.Jobs.Add(job);
        await _db.SaveChangesAsync(ct);
        return job;
    }

    public async Task<Job?> UpdateAsync(Job job, CancellationToken ct = default)
    {
        var existing = await _db.Jobs.FindAsync([job.Id], ct);
        if (existing is null) return null;

        _db.Entry(existing).CurrentValues.SetValues(job);
        await _db.SaveChangesAsync(ct);
        return existing;
    }

    public async Task<bool> SetAcceptedOfferAsync(Guid jobId, Guid offerId, CancellationToken ct = default)
    {
        var job = await _db.Jobs.FindAsync([jobId], ct);
        if (job is null) return false;
        job.AcceptedOfferId = offerId;
        await _db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default)
    {
        var job = await _db.Jobs.FindAsync([id], ct);
        if (job is null) return false;
        _db.Jobs.Remove(job);
        await _db.SaveChangesAsync(ct);
        return true;
    }
}
