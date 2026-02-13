using System.Text.Json;
using AMCS.Infrastructure.Application.DTOs;
using AMCS.Infrastructure.Domain.Entities;
using AMCS.Infrastructure.Domain.Repositories;

namespace AMCS.Infrastructure.Application.Services;

public sealed class JobOfferService : IJobOfferService
{
    private readonly IJobOfferRepository _offerRepo;
    private readonly IJobRepository _jobRepo;
    private readonly IContractorRepository _contractorRepo;
    private readonly IOutboxStore _outboxStore;

    public JobOfferService(
        IJobOfferRepository offerRepo,
        IJobRepository jobRepo,
        IContractorRepository contractorRepo,
        IOutboxStore outboxStore)
    {
        _offerRepo = offerRepo;
        _jobRepo = jobRepo;
        _contractorRepo = contractorRepo;
        _outboxStore = outboxStore;
    }

    public async Task<JobOfferDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var offer = await _offerRepo.GetByIdAsync(id, ct);
        return offer is null ? null : ToDto(offer);
    }

    public async Task<IReadOnlyList<JobOfferDto>> GetByJobIdAsync(Guid jobId, CancellationToken ct = default)
    {
        var offers = await _offerRepo.GetByJobIdAsync(jobId, ct);
        return offers.Select(ToDto).ToList();
    }

    public async Task<JobOfferDto> CreateAsync(JobOfferCreateDto dto, CancellationToken ct = default)
    {
        var job = await _jobRepo.GetByIdAsync(dto.JobId, ct)
            ?? throw new ArgumentException($"Job '{dto.JobId}' not found.", nameof(dto.JobId));
        var contractor = await _contractorRepo.GetByIdAsync(dto.ContractorId, ct)
            ?? throw new ArgumentException($"Contractor '{dto.ContractorId}' not found.", nameof(dto.ContractorId));

        var offer = new JobOffer
        {
            Id = Guid.NewGuid(),
            Price = dto.Price,
            JobId = dto.JobId,
            ContractorId = contractor.Id,
            CreatedAt = DateTime.UtcNow
        };
        var created = await _offerRepo.CreateAsync(offer, ct);
        return ToDto(created);
    }

    public async Task<JobOfferDto?> UpdateAsync(Guid id, decimal price, CancellationToken ct = default)
    {
        var existing = await _offerRepo.GetByIdAsync(id, ct);
        if (existing is null) return null;
        existing.Price = price;
        var updated = await _offerRepo.UpdateAsync(existing, ct);
        return updated is null ? null : ToDto(updated);
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        _offerRepo.DeleteAsync(id, ct);

    public async Task<bool> AcceptOfferAsync(Guid offerId, Guid customerId, CancellationToken ct = default)
    {
        var offer = await _offerRepo.GetByIdAsync(offerId, ct);
        if (offer is null) return false;

        var job = await _jobRepo.GetByIdAsync(offer.JobId, ct);
        if (job is null || job.CustomerId != customerId)
            throw new InvalidOperationException("Job not found or customer does not own this job.");

        job.AcceptedOfferId = offer.Id;

        // Outbox pattern: write event in same transaction as domain change
        var payload = JsonSerializer.Serialize(new
        {
            JobId = job.Id,
            OfferId = offer.Id,
            CustomerId = customerId,
            ContractorId = offer.ContractorId,
            AcceptedAt = DateTime.UtcNow
        });
        _outboxStore.Add(new OutboxMessage
        {
            Id = Guid.NewGuid(),
            Type = "JobOfferAccepted",
            Payload = payload,
            CreatedAt = DateTime.UtcNow
        });

        await _jobRepo.UpdateAsync(job, ct);
        return true;
    }

    private static JobOfferDto ToDto(JobOffer o) => new(o.Id, o.Price, o.JobId, o.ContractorId, o.CreatedAt);
}
