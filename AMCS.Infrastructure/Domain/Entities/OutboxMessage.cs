namespace AMCS.Infrastructure.Domain.Entities;

/// <summary>Outbox message for reliable event publishing. Written in same transaction as domain changes.</summary>
public class OutboxMessage
{
    public Guid Id { get; set; }
    public required string Type { get; set; }
    public required string Payload { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? ProcessedAt { get; set; }
    public string? Error { get; set; }
}
