namespace AMCS.Infrastructure.Domain.Entities;

/// <summary>Job aggregate root.</summary>
public class Job
{
    public Guid Id { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime DueDate { get; set; }
    public decimal Budget { get; set; }
    public required string Description { get; set; }
    public Guid CustomerId { get; set; }
    public Guid? AcceptedOfferId { get; set; }

    public Customer Customer { get; set; } = null!;
    public JobOffer? AcceptedOffer { get; set; }
    public ICollection<JobOffer> JobOffers { get; set; } = [];
}
