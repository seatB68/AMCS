using AMCS.Infrastructure.Application.DTOs;

namespace AMCS.Infrastructure.Application.Services;

public interface IJobService
{
    Task<IReadOnlyList<JobDto>> GetAllAsync(int skip, int take, CancellationToken ct = default);
    Task<JobDto?> GetByIdAsync(Guid id, CancellationToken ct = default);
    /// <summary>Creates job. When queue is configured: publishes command (IsQueued=true). Otherwise: persists directly (IsQueued=false).</summary>
    Task<CreateJobResult> CreateAsync(JobCreateDto dto, CancellationToken ct = default);
    Task<JobDto?> UpdateAsync(Guid id, JobUpdateDto dto, CancellationToken ct = default);
    Task<bool> DeleteAsync(Guid id, CancellationToken ct = default);
}
