using AMCS.Infrastructure.Messaging;

namespace AMCS.Infrastructure.Domain.Repositories;

/// <summary>Publishes domain events directly to a queue (Azure Storage Queue, Service Bus, RabbitMQ).</summary>
public interface IEventQueuePublisher
{
    Task PublishAsync(QueueEvent evt, CancellationToken ct = default);
}
