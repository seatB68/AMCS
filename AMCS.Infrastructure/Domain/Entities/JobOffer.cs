namespace AMCS.Infrastructure.Domain.Entities;

/// <summary>Job offer entity (part of Job aggregate).</summary>
public class JobOffer
{
    public Guid Id { get; set; }
    public decimal Price { get; set; }
    public Guid JobId { get; set; }
    public Guid ContractorId { get; set; }
    public DateTime CreatedAt { get; set; }

    public Job Job { get; set; } = null!;
    public Contractor Contractor { get; set; } = null!;
}
