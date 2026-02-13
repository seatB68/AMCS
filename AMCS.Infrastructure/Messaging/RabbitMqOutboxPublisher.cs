using System.Text;
using AMCS.Infrastructure.Domain.Repositories;
using Microsoft.Extensions.Logging;
using RabbitMQ.Client;

namespace AMCS.Infrastructure.Messaging;

public sealed class RabbitMqPublisher : IEventQueuePublisher, IDisposable
{
    private readonly string _connectionString;
    private readonly ILogger<RabbitMqPublisher> _logger;
    private IConnection? _connection;
    private IModel? _channel;
    private readonly object _lock = new();
    private const string ExchangeName = "amcs.outbox";
    private const string QueueName = "amcs.outbox.events";

    public RabbitMqPublisher(string connectionString, ILogger<RabbitMqPublisher> logger)
    {
        _connectionString = connectionString;
        _logger = logger;
    }

    public async Task PublishAsync(QueueEvent evt, CancellationToken ct = default)
    {
        await Task.Run(() =>
        {
            EnsureConnected();
            if (_channel is null) return;

            var body = Encoding.UTF8.GetBytes(evt.Payload);
            var props = _channel.CreateBasicProperties();
            props.Persistent = true;
            props.ContentType = "application/json";
            props.MessageId = evt.Id.ToString();

            _channel.BasicPublish(ExchangeName, evt.Type, props, body);
            _logger.LogInformation("Published {Type} {Id} to queue", evt.Type, evt.Id);
        }, ct);
    }

    private void EnsureConnected()
    {
        if (_connection?.IsOpen == true) return;

        lock (_lock)
        {
            if (_connection?.IsOpen == true) return;

            try
            {
                var factory = new ConnectionFactory
                {
                    Uri = new Uri(_connectionString),
                    AutomaticRecoveryEnabled = true,
                    DispatchConsumersAsync = false
                };
                _connection = factory.CreateConnection();
                _channel = _connection.CreateModel();
                _channel.ExchangeDeclare(ExchangeName, ExchangeType.Topic, durable: true);
                _channel.QueueDeclare(QueueName, durable: true, exclusive: false, autoDelete: false);
                _channel.QueueBind(QueueName, ExchangeName, "#");
                _logger.LogInformation("Connected to RabbitMQ");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to connect to RabbitMQ");
                throw;
            }
        }
    }

    public void Dispose() => _connection?.Close();
}
