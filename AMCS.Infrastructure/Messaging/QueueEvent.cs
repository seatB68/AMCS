namespace AMCS.Infrastructure.Messaging;

/// <summary>Event envelope for publishing to a queue (Azure Storage, Service Bus, RabbitMQ).</summary>
public record QueueEvent(Guid Id, string Type, string Payload, DateTime CreatedAt);
