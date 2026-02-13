using System.Text.Json;
using AMCS.Infrastructure.Application.DTOs;
using AMCS.Infrastructure.Domain.Entities;
using AMCS.Infrastructure.Domain.Repositories;
using AMCS.Infrastructure.Messaging;
using Microsoft.Extensions.Configuration;

namespace AMCS.Infrastructure.Application.Services;

public sealed class JobOfferService : IJobOfferService
{
    private readonly IJobOfferRepository _offerRepo;
    private readonly IJobRepository _jobRepo;
    private readonly IContractorRepository _contractorRepo;
    private readonly IEventQueuePublisher _queuePublisher;
    private readonly IConfiguration _configuration;

    public JobOfferService(
        IJobOfferRepository offerRepo,
        IJobRepository jobRepo,
        IContractorRepository contractorRepo,
        IEventQueuePublisher queuePublisher,
        IConfiguration configuration)
    {
        _offerRepo = offerRepo;
        _jobRepo = jobRepo;
        _contractorRepo = contractorRepo;
        _queuePublisher = queuePublisher;
        _configuration = configuration;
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

    public async Task<CreateJobOfferResult> CreateAsync(JobOfferCreateDto dto, CancellationToken ct = default)
    {
        var job = await _jobRepo.GetByIdAsync(dto.JobId, ct)
            ?? throw new ArgumentException($"Job '{dto.JobId}' not found.", nameof(dto.JobId));
        var contractor = await _contractorRepo.GetByIdAsync(dto.ContractorId, ct)
            ?? throw new ArgumentException($"Contractor '{dto.ContractorId}' not found.", nameof(dto.ContractorId));

        var offerId = Guid.NewGuid();
        var createdAt = DateTime.UtcNow;
        var cmd = new JobOfferCreateCommand(offerId, dto.JobId, contractor.Id, dto.Price, createdAt);
        var payload = JsonSerializer.Serialize(cmd);

        var useQueue = !string.IsNullOrEmpty(_configuration.GetConnectionString("Storage"));

        if (useQueue)
        {
            await _queuePublisher.PublishAsync(new QueueEvent(Guid.NewGuid(), "JobOfferCreateCommand", payload, DateTime.UtcNow), ct);
            return new CreateJobOfferResult(null, offerId, IsQueued: true);
        }

        var offer = new JobOffer { Id = offerId, Price = dto.Price, JobId = dto.JobId, ContractorId = contractor.Id, CreatedAt = createdAt };
        var created = await _offerRepo.CreateAsync(offer, ct);
        return new CreateJobOfferResult(ToDto(created), created.Id, IsQueued: false);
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

    public async Task<AcceptOfferResult> AcceptOfferAsync(Guid offerId, Guid customerId, CancellationToken ct = default)
    {
        var offer = await _offerRepo.GetByIdAsync(offerId, ct);
        if (offer is null) return new AcceptOfferResult(Success: false, IsQueued: false);

        var job = await _jobRepo.GetByIdAsync(offer.JobId, ct);
        if (job is null || job.CustomerId != customerId)
            throw new InvalidOperationException("Job not found or customer does not own this job.");

        var acceptedAt = DateTime.UtcNow;
        var cmd = new JobOfferAcceptCommand(job.Id, offer.Id, customerId, offer.ContractorId, acceptedAt);
        var payload = JsonSerializer.Serialize(cmd);

        var useQueue = !string.IsNullOrEmpty(_configuration.GetConnectionString("Storage"));

        if (useQueue)
        {
            await _queuePublisher.PublishAsync(new QueueEvent(Guid.NewGuid(), "JobOfferAcceptCommand", payload, DateTime.UtcNow), ct);
            return new AcceptOfferResult(Success: true, IsQueued: true);
        }

        await _jobRepo.SetAcceptedOfferAsync(job.Id, offer.Id, ct);
        return new AcceptOfferResult(Success: true, IsQueued: false);
    }

    private static JobOfferDto ToDto(JobOffer o) => new(o.Id, o.Price, o.JobId, o.ContractorId, o.CreatedAt);
}
