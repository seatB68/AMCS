using AMCS.Infrastructure.Domain.Entities;

namespace AMCS.Infrastructure.Domain.Repositories;

/// <summary>Publishes outbox messages to a message queue.</summary>
public interface IOutboxQueuePublisher
{
    Task PublishAsync(OutboxMessage message, CancellationToken ct = default);
}
