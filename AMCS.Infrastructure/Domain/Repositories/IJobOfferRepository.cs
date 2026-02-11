using AMCS.Infrastructure.Domain.Entities;

namespace AMCS.Infrastructure.Domain.Repositories;

public interface IJobOfferRepository
{
    Task<JobOffer?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<JobOffer>> GetByJobIdAsync(Guid jobId, CancellationToken ct = default);
    Task<JobOffer> CreateAsync(JobOffer offer, CancellationToken ct = default);
    Task<JobOffer?> UpdateAsync(JobOffer offer, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
}
