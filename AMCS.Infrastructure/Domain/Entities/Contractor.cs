namespace AMCS.Infrastructure.Domain.Entities;

/// <summary>Contractor aggregate root (business).</summary>
public class Contractor
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public decimal Rating { get; set; }

    public ICollection<JobOffer> JobOffers { get; set; } = [];
}
