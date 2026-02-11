using AMCS.Infrastructure.Data;
using AMCS.Infrastructure.Domain.Entities;
using AMCS.Infrastructure.Domain.Repositories;
using Microsoft.EntityFrameworkCore;

namespace AMCS.Infrastructure.Repositories;

public sealed class CustomerRepository : ICustomerRepository
{
    private readonly MarketplaceDbContext _db;

    public CustomerRepository(MarketplaceDbContext db) => _db = db;

    public async Task<Customer?> GetByIdAsync(Guid id, CancellationToken ct = default) =>
        await _db.Customers.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);

    public async Task<IReadOnlyList<Customer>> SearchAsync(Guid? id = null, string? lastNameContains = null, int skip = 0, int take = 50, CancellationToken ct = default)
    {
        var query = _db.Customers.AsNoTracking();

        if (id.HasValue)
            query = query.Where(c => c.Id == id.Value);

        if (!string.IsNullOrWhiteSpace(lastNameContains))
        {
            var searchTerm = lastNameContains.Trim();
            var pattern = $"%{searchTerm}%";
            // Use provider-agnostic LIKE with ToLower for case-insensitive search so EF can translate to SQL
            query = query.Where(c => EF.Functions.Like(c.LastName.ToLower(), pattern.ToLower()));
        }

        return await query
            .OrderBy(c => c.LastName)
            .ThenBy(c => c.FirstName)
            .Skip(skip)
            .Take(Math.Min(take, 100))
            .ToListAsync(ct);
    }

    public async Task<Customer> CreateAsync(Customer customer, CancellationToken ct = default)
    {
        if (customer.Id == default)
            customer.Id = Guid.NewGuid();
        _db.Customers.Add(customer);
        await _db.SaveChangesAsync(ct);
        return customer;
    }
}
