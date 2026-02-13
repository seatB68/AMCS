using System.Text;
using AMCS.Infrastructure.Domain.Entities;
using AMCS.Infrastructure.Domain.Repositories;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Logging;

namespace AMCS.Infrastructure.Messaging;

public sealed class AzureServiceBusOutboxPublisher : IOutboxQueuePublisher, IAsyncDisposable
{
    private readonly string _connectionString;
    private readonly string _queueName;
    private readonly ILogger<AzureServiceBusOutboxPublisher> _logger;
    private ServiceBusClient? _client;
    private ServiceBusSender? _sender;

    public AzureServiceBusOutboxPublisher(
        string connectionString,
        string queueName,
        ILogger<AzureServiceBusOutboxPublisher> logger)
    {
        _connectionString = connectionString;
        _queueName = queueName;
        _logger = logger;
    }

    public async Task PublishAsync(OutboxMessage message, CancellationToken ct = default)
    {
        _client ??= new ServiceBusClient(_connectionString);
        _sender ??= _client.CreateSender(_queueName);

        var serviceBusMessage = new ServiceBusMessage(Encoding.UTF8.GetBytes(message.Payload))
        {
            MessageId = message.Id.ToString(),
            ContentType = "application/json",
            Subject = message.Type
        };

        await _sender.SendMessageAsync(serviceBusMessage, ct);
        _logger.LogInformation("Published {Type} {Id} to Azure Service Bus queue", message.Type, message.Id);
    }

    public async ValueTask DisposeAsync()
    {
        if (_sender is not null)
            await _sender.DisposeAsync();
        if (_client is not null)
            await _client.DisposeAsync();
    }
}
