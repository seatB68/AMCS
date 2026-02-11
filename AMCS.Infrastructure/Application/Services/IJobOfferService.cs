using AMCS.Infrastructure.Application.DTOs;

namespace AMCS.Infrastructure.Application.Services;

public interface IJobOfferService
{
    Task<JobOfferDto?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<JobOfferDto>> GetByJobIdAsync(Guid jobId, CancellationToken ct = default);
    Task<JobOfferDto> CreateAsync(JobOfferCreateDto dto, CancellationToken ct = default);
    Task<JobOfferDto?> UpdateAsync(Guid id, decimal price, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
    Task<bool> AcceptOfferAsync(Guid offerId, Guid customerId, CancellationToken ct = default);
}
