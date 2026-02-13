using AMCS.Infrastructure.Application.DTOs;
using AMCS.Infrastructure.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace AMCS.Controllers;

[ApiController]
[Route("joboffers")]
public sealed class JobOffersController : ControllerBase
{
    private readonly IJobOfferService _service;

    public JobOffersController(IJobOfferService service) => _service = service;

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(JobOfferDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<JobOfferDto>> GetById(Guid id, CancellationToken ct = default)
    {
        var offer = await _service.GetByIdAsync(id, ct);
        return offer is null ? NotFound() : Ok(offer);
    }

    [HttpGet("job/{jobId:guid}")]
    [ProducesResponseType(typeof(IEnumerable<JobOfferDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<JobOfferDto>>> GetByJobId(Guid jobId, CancellationToken ct = default)
    {
        var offers = await _service.GetByJobIdAsync(jobId, ct);
        return Ok(offers);
    }

    [HttpPost]
    [ProducesResponseType(typeof(JobOfferDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<JobOfferDto>> Create([FromBody] JobOfferCreateDto dto, CancellationToken ct = default)
    {
        try
        {
            var result = await _service.CreateAsync(dto, ct);
            if (result.IsQueued)
                return AcceptedAtAction(nameof(GetById), new { id = result.Id }, new { offerId = result.Id, message = "Offer creation queued. Poll GET /joboffers/{id} for status." });
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result.Offer);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { error = ex.Message });
        }
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(typeof(JobOfferDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<JobOfferDto>> Update(Guid id, [FromBody] JobOfferUpdateDto request, CancellationToken ct = default)
    {
        var offer = await _service.UpdateAsync(id, request.Price, ct);
        return offer is null ? NotFound() : Ok(offer);
    }

    [HttpDelete("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct = default)
    {
        var deleted = await _service.DeleteAsync(id, ct);
        return deleted ? NoContent() : NotFound();
    }

    /// <summary>
    /// Customer accepts a JobOffer. Requires customerId to verify ownership of the Job.
    /// </summary>
    [HttpPost("accept")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AcceptOffer([FromBody] AcceptOfferRequest request, CancellationToken ct = default)
    {
        if (request.CustomerId == default)
            return BadRequest(new { error = "CustomerId is required." });

        var result = await _service.AcceptOfferAsync(request.OfferId, request.CustomerId, ct);
        if (!result.Success) return NotFound();
        return result.IsQueued
            ? Accepted(new { message = "Offer acceptance queued." })
            : Ok(new { message = "Offer accepted." });
    }
}
