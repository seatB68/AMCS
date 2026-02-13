using System.Text.Json;
using AMCS.Infrastructure.Domain.Repositories;
using Azure.Storage.Queues;
using Microsoft.Extensions.Logging;

namespace AMCS.Infrastructure.Messaging;

/// <summary>Publishes events directly to Azure Storage Queue. Works with Azurite locally (UseDevelopmentStorage=true).</summary>
public sealed class AzureStorageQueuePublisher : IEventQueuePublisher, IAsyncDisposable
{
    private readonly QueueClient _queueClient;
    private readonly ILogger<AzureStorageQueuePublisher> _logger;

    public AzureStorageQueuePublisher(
        string connectionString,
        string queueName,
        ILogger<AzureStorageQueuePublisher> logger)
    {
        _queueClient = new QueueClient(connectionString, queueName);
        _logger = logger;
    }

    public async Task PublishAsync(QueueEvent evt, CancellationToken ct = default)
    {
        await _queueClient.CreateIfNotExistsAsync(cancellationToken: ct);

        var envelope = new { evt.Id, evt.Type, evt.Payload, evt.CreatedAt };
        var body = JsonSerializer.Serialize(envelope);

        await _queueClient.SendMessageAsync(body, ct);
        _logger.LogInformation("Published {Type} {Id} to Azure Storage Queue", evt.Type, evt.Id);
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;
}
