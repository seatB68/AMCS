using AMCS.Infrastructure.Application.DTOs;
using AMCS.Infrastructure.Domain.Entities;
using AMCS.Infrastructure.Domain.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace AMCS.Controllers;

[ApiController]
[Route("customers")]
public sealed class CustomersController : ControllerBase
{
    private readonly ICustomerRepository _repo;

    public CustomersController(ICustomerRepository repo) => _repo = repo;

    /// <summary>
    /// Search customers by ID or part of Last Name.
    /// Example: GET /customers?lastName=smi or GET /customers?id=guid
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(IEnumerable<CustomerSearchResult>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<CustomerSearchResult>>> Search(
        [FromQuery] Guid? id = null,
        [FromQuery] string? lastName = null,
        [FromQuery] int skip = 0,
        [FromQuery] int take = 50,
        CancellationToken ct = default)
    {
        if (!id.HasValue && string.IsNullOrWhiteSpace(lastName))
            return BadRequest("Provide at least one of: id, lastName");

        take = Math.Clamp(take, 1, 100);

        var customers = await _repo.SearchAsync(id, lastNameContains: lastName, skip, take, ct);
        var result = customers.Select(c => new CustomerSearchResult(c.FirstName, c.LastName, c.Id));
        return Ok(result);
    }

    /// <summary>
    /// GET /customers/{id:guid} - get by ID. GET /customers/smi - search by last name contains.
    /// </summary>
    [HttpGet("{search}")]
    [ProducesResponseType(typeof(IEnumerable<CustomerSearchResult>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IEnumerable<CustomerSearchResult>>> GetOrSearch(string search, [FromQuery] int skip = 0, [FromQuery] int take = 50, CancellationToken ct = default)
    {
        take = Math.Clamp(take, 1, 100);
        if (Guid.TryParse(search, out var guidId))
        {
            var byId = await _repo.GetByIdAsync(guidId, ct);
            if (byId is not null)
                return Ok(new[] { new CustomerSearchResult(byId.FirstName, byId.LastName, byId.Id) });
        }
        var customers = await _repo.SearchAsync(lastNameContains: search, skip: skip, take: take, ct: ct);
        return Ok(customers.Select(c => new CustomerSearchResult(c.FirstName, c.LastName, c.Id)));
    }

    [HttpPost]
    [ProducesResponseType(typeof(CustomerDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<CustomerDto>> Create([FromBody] CustomerCreateDto dto, CancellationToken ct = default)
    {
        var customer = new Customer
        {
            Id = dto.Id ?? default,
            FirstName = dto.FirstName,
            LastName = dto.LastName
        };
        var created = await _repo.CreateAsync(customer, ct);
        return CreatedAtAction(nameof(GetOrSearch), new { search = created.Id }, ToDto(created));
    }

    private static CustomerDto ToDto(Customer c) => new(c.Id, c.FirstName, c.LastName);
}

public record CustomerSearchResult(string FirstName, string LastName, Guid Id);
