using AMCS.Infrastructure.Application.DTOs;

namespace AMCS.Infrastructure.Application;

/// <summary>Result of job creation — either persisted directly or queued for consumer.</summary>
public record CreateJobResult(JobDto? Job, Guid Id, bool IsQueued);
