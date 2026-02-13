using System.Text;
using AMCS.Infrastructure.Domain.Repositories;
using Azure.Messaging.ServiceBus;
using Microsoft.Extensions.Logging;

namespace AMCS.Infrastructure.Messaging;

public sealed class AzureServiceBusPublisher : IEventQueuePublisher, IAsyncDisposable
{
    private readonly string _connectionString;
    private readonly string _queueName;
    private readonly ILogger<AzureServiceBusPublisher> _logger;
    private ServiceBusClient? _client;
    private ServiceBusSender? _sender;

    public AzureServiceBusPublisher(
        string connectionString,
        string queueName,
        ILogger<AzureServiceBusPublisher> logger)
    {
        _connectionString = connectionString;
        _queueName = queueName;
        _logger = logger;
    }

    public async Task PublishAsync(QueueEvent evt, CancellationToken ct = default)
    {
        _client ??= new ServiceBusClient(_connectionString);
        _sender ??= _client.CreateSender(_queueName);

        var serviceBusMessage = new ServiceBusMessage(Encoding.UTF8.GetBytes(evt.Payload))
        {
            MessageId = evt.Id.ToString(),
            ContentType = "application/json",
            Subject = evt.Type
        };

        await _sender.SendMessageAsync(serviceBusMessage, ct);
        _logger.LogInformation("Published {Type} {Id} to Azure Service Bus queue", evt.Type, evt.Id);
    }

    public async ValueTask DisposeAsync()
    {
        if (_sender is not null)
            await _sender.DisposeAsync();
        if (_client is not null)
            await _client.DisposeAsync();
    }
}
