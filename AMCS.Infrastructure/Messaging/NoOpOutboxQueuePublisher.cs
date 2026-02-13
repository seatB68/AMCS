using AMCS.Infrastructure.Domain.Entities;
using AMCS.Infrastructure.Domain.Repositories;

namespace AMCS.Infrastructure.Messaging;

/// <summary>No-op publisher when queue is not configured. Messages are still logged by OutboxProcessor.</summary>
public sealed class NoOpOutboxQueuePublisher : IOutboxQueuePublisher
{
    public Task PublishAsync(OutboxMessage message, CancellationToken ct = default) => Task.CompletedTask;
}
