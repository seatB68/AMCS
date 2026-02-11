namespace AMCS.Infrastructure.Domain.Entities;

/// <summary>Customer aggregate root (DDD).</summary>
public class Customer
{
    public Guid Id { get; set; }
    public required string FirstName { get; set; }
    public required string LastName { get; set; }

    public ICollection<Job> Jobs { get; set; } = [];
}
