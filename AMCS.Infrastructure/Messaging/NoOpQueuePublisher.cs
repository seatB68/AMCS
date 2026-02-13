using AMCS.Infrastructure.Domain.Repositories;

namespace AMCS.Infrastructure.Messaging;

/// <summary>No-op publisher when no queue is configured.</summary>
public sealed class NoOpQueuePublisher : IEventQueuePublisher
{
    public Task PublishAsync(QueueEvent evt, CancellationToken ct = default) => Task.CompletedTask;
}
