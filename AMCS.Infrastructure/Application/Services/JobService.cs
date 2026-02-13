using System.Text.Json;
using AMCS.Infrastructure.Application.DTOs;
using AMCS.Infrastructure.Domain.Entities;
using AMCS.Infrastructure.Domain.Repositories;
using AMCS.Infrastructure.Messaging;
using Microsoft.Extensions.Configuration;

namespace AMCS.Infrastructure.Application.Services;

public sealed class JobService : IJobService
{
    private readonly IJobRepository _jobRepo;
    private readonly ICustomerRepository _customerRepo;
    private readonly IEventQueuePublisher _queuePublisher;
    private readonly IConfiguration _configuration;

    public JobService(IJobRepository jobRepo, ICustomerRepository customerRepo, IEventQueuePublisher queuePublisher, IConfiguration configuration)
    {
        _jobRepo = jobRepo;
        _customerRepo = customerRepo;
        _queuePublisher = queuePublisher;
        _configuration = configuration;
    }

    public async Task<IReadOnlyList<JobDto>> GetAllAsync(int skip, int take, CancellationToken ct = default)
    {
        var jobs = await _jobRepo.GetAllAsync(skip, take, ct);
        return jobs.Select(ToDto).ToList();
    }

    public async Task<JobDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var job = await _jobRepo.GetByIdAsync(id, ct);
        return job is null ? null : ToDto(job);
    }

    public async Task<CreateJobResult> CreateAsync(JobCreateDto dto, CancellationToken ct = default)
    {
        var customer = await _customerRepo.GetByIdAsync(dto.CustomerId, ct)
            ?? throw new ArgumentException($"Customer '{dto.CustomerId}' not found.", nameof(dto.CustomerId));

        var jobId = Guid.NewGuid();
        var cmd = new JobCreateCommand(jobId, dto.CustomerId, dto.Description, dto.Budget, dto.StartDate, dto.DueDate);
        var payload = JsonSerializer.Serialize(cmd);

        var useQueue = !string.IsNullOrEmpty(_configuration.GetConnectionString("Storage"));

        if (useQueue)
        {
            await _queuePublisher.PublishAsync(new QueueEvent(Guid.NewGuid(), "JobCreateCommand", payload, DateTime.UtcNow), ct);
            return new CreateJobResult(null, jobId, IsQueued: true);
        }

        var job = new Job
        {
            Id = jobId,
            StartDate = dto.StartDate,
            DueDate = dto.DueDate,
            Budget = dto.Budget,
            Description = dto.Description,
            CustomerId = dto.CustomerId
        };
        var created = await _jobRepo.CreateAsync(job, ct);
        return new CreateJobResult(ToDto(created), created.Id, IsQueued: false);
    }

    public async Task<JobDto?> UpdateAsync(Guid id, JobUpdateDto dto, CancellationToken ct = default)
    {
        var existing = await _jobRepo.GetByIdAsync(id, ct);
        if (existing is null) return null;

        if (dto.StartDate.HasValue) existing.StartDate = dto.StartDate.Value;
        if (dto.DueDate.HasValue) existing.DueDate = dto.DueDate.Value;
        if (dto.Budget.HasValue) existing.Budget = dto.Budget.Value;
        if (dto.Description is not null) existing.Description = dto.Description;

        var updated = await _jobRepo.UpdateAsync(existing, ct);
        return updated is null ? null : ToDto(updated);
    }

    public Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        _jobRepo.DeleteAsync(id, ct);

    private static JobDto ToDto(Job j) => new(
        j.Id,
        j.StartDate,
        j.DueDate,
        j.Budget,
        j.Description,
        j.CustomerId,
        j.Customer?.FirstName != null ? $"{j.Customer.FirstName} {j.Customer.LastName}" : null,
        j.AcceptedOfferId
    );
}
