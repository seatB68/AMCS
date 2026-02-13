using AMCS.Infrastructure.Application.DTOs;
using AMCS.Infrastructure.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace AMCS.Controllers;

[ApiController]
[Route("jobs")]
public sealed class JobsController : ControllerBase
{
    private readonly IJobService _service;

    public JobsController(IJobService service) => _service = service;

    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<JobDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<JobDto>>> GetAll(
        [FromQuery] int skip = 0,
        [FromQuery] int take = 50,
        CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 100);
        var jobs = await _service.GetAllAsync(skip, take, ct);
        return Ok(jobs);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(JobDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<JobDto>> GetById(Guid id, CancellationToken ct = default)
    {
        var job = await _service.GetByIdAsync(id, ct);
        return job is null ? NotFound() : Ok(job);
    }

    [HttpPost]
    [ProducesResponseType(typeof(JobDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<JobDto>> Create([FromBody] JobCreateDto dto, CancellationToken ct = default)
    {
        try
        {
            var result = await _service.CreateAsync(dto, ct);
            if (result.IsQueued)
                return AcceptedAtAction(nameof(GetById), new { id = result.Id }, new { jobId = result.Id, message = "Job creation queued. Poll GET /jobs/{id} for status." });
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result.Job);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(JobDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<JobDto>> Update(Guid id, [FromBody] JobUpdateDto dto, CancellationToken ct = default)
    {
        var job = await _service.UpdateAsync(id, dto, ct);
        return job is null ? NotFound() : Ok(job);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct = default)
    {
        var deleted = await _service.DeleteAsync(id, ct);
        return deleted ? NoContent() : NotFound();
    }
}
