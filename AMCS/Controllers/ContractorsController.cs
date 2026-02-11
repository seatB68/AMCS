using AMCS.Infrastructure.Application.DTOs;
using AMCS.Infrastructure.Domain.Entities;
using AMCS.Infrastructure.Domain.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace AMCS.Controllers;

[ApiController]
[Route("contractors")]
public sealed class ContractorsController : ControllerBase
{
    private readonly IContractorRepository _repo;

    public ContractorsController(IContractorRepository repo) => _repo = repo;

    /// <summary>
    /// Search contractors by ID or part of Name.
    /// Example: GET /contractors?name=build or GET /contractors?id=guid
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<ContractorDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<ContractorDto>>> Search(
        [FromQuery] Guid? id = null,
        [FromQuery] string? name = null,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 50,
        CancellationToken ct = default)
    {
        if (!id.HasValue && string.IsNullOrWhiteSpace(name))
            return BadRequest("Provide at least one of: id, name");

        take = Math.Clamp(take, 1, 100);

        var contractors = await _repo.SearchAsync(id, name, skip, take, ct);
        return Ok(contractors.Select(ToDto));
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(ContractorDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ContractorDto>> GetById(Guid id, CancellationToken ct = default)
    {
        var contractor = await _repo.GetByIdAsync(id, ct);
        return contractor is null ? NotFound() : Ok(ToDto(contractor));
    }

    [HttpPost]
    [ProducesResponseType(typeof(ContractorDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<ContractorDto>> Create([FromBody] ContractorCreateDto dto, CancellationToken ct = default)
    {
        var contractor = new Contractor
        {
            Id = dto.Id ?? default,
            Name = dto.Name,
            Rating = dto.Rating
        };
        var created = await _repo.CreateAsync(contractor, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ToDto(created));
    }

    private static ContractorDto ToDto(Contractor c) => new(c.Id, c.Name, c.Rating);
}
