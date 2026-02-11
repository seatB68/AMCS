using AMCS.Infrastructure.Domain.Entities;

namespace AMCS.Infrastructure.Domain.Repositories;

public interface ICustomerRepository
{
    Task<Customer?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<Customer>> SearchAsync(Guid? id = null, string? lastNameContains = null, int skip = 0, int take = 50, CancellationToken ct = default);
    Task<Customer> CreateAsync(Customer customer, CancellationToken ct = default);
}
