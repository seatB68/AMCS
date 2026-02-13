using AMCS.Infrastructure.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace AMCS.Infrastructure.Data;

/// <summary>EF Core DbContext for marketplace aggregates (DDD persistence).</summary>
public sealed class MarketplaceDbContext : DbContext
{
    public MarketplaceDbContext(DbContextOptions<MarketplaceDbContext> options) : base(options) { }

    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Contractor> Contractors => Set<Contractor>();
    public DbSet<Job> Jobs => Set<Job>();
    public DbSet<JobOffer> JobOffers => Set<JobOffer>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Customer>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.FirstName).HasMaxLength(200);
            e.Property(c => c.LastName).HasMaxLength(200);
            e.HasIndex(c => c.LastName);
        });

        modelBuilder.Entity<Contractor>(e =>
        {
            e.HasKey(c => c.Id);
            e.Property(c => c.Name).HasMaxLength(500);
            e.HasIndex(c => c.Name);
        });

        modelBuilder.Entity<Job>(e =>
        {
            e.HasKey(j => j.Id);
            e.Property(j => j.Description).HasMaxLength(4000);
            e.HasOne(j => j.Customer).WithMany(c => c.Jobs).HasForeignKey(j => j.CustomerId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(j => j.AcceptedOffer).WithMany().HasForeignKey(j => j.AcceptedOfferId).OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<JobOffer>(e =>
        {
            e.HasKey(o => o.Id);
            e.HasOne(o => o.Job).WithMany(j => j.JobOffers).HasForeignKey(o => o.JobId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(o => o.Contractor).WithMany(c => c.JobOffers).HasForeignKey(o => o.ContractorId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<OutboxMessage>(e =>
        {
            e.HasKey(o => o.Id);
            e.Property(o => o.Type).HasMaxLength(200);
            e.Property(o => o.Payload).HasMaxLength(8000);
            e.Property(o => o.Error).HasMaxLength(2000);
            e.HasIndex(o => o.CreatedAt);
        });
    }
}
