using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace AMCS.Infrastructure.Messaging;

/// <summary>Consumes messages from Azure Storage Queue and persists Job/JobOffer commands.</summary>
public sealed class QueueConsumerHostedService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<QueueConsumerHostedService> _logger;
    private readonly string _connectionString;
    private readonly string _queueName;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan VisibilityTimeout = TimeSpan.FromMinutes(2);

    public QueueConsumerHostedService(
        IServiceScopeFactory scopeFactory,
        ILogger<QueueConsumerHostedService> logger,
        string connectionString,
        string queueName)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _connectionString = connectionString;
        _queueName = queueName;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var client = new Azure.Storage.Queues.QueueClient(_connectionString, _queueName);
        await client.CreateIfNotExistsAsync(cancellationToken: stoppingToken);

        _logger.LogInformation("Queue consumer started, polling {Queue}", _queueName);

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                var messages = await client.ReceiveMessagesAsync(
                    maxMessages: 5,
                    visibilityTimeout: VisibilityTimeout,
                    cancellationToken: stoppingToken);

                foreach (var msg in messages.Value)
                {
                    await ProcessMessageAsync(client, msg, stoppingToken);
                }
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Queue consumer error");
            }

            await Task.Delay(PollInterval, stoppingToken);
        }
    }

    private async Task ProcessMessageAsync(
        Azure.Storage.Queues.QueueClient client,
        Azure.Storage.Queues.Models.QueueMessage msg,
        CancellationToken ct)
    {
        try
        {
            var bodyText = Encoding.UTF8.GetString(msg.Body.ToArray());
            var envelope = JsonSerializer.Deserialize<QueueMessageEnvelope>(bodyText,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (envelope is null)
            {
                _logger.LogWarning("Invalid message format, discarding");
                await client.DeleteMessageAsync(msg.MessageId, msg.PopReceipt, ct);
                return;
            }

            await using var scope = _scopeFactory.CreateAsyncScope();

            switch (envelope.Type)
            {
                case "JobCreateCommand":
                    await HandleJobCreateAsync(scope.ServiceProvider, envelope.Payload, ct);
                    break;
                case "JobOfferCreateCommand":
                    await HandleJobOfferCreateAsync(scope.ServiceProvider, envelope.Payload, ct);
                    break;
                case "JobOfferAcceptCommand":
                    await HandleJobOfferAcceptAsync(scope.ServiceProvider, envelope.Payload, ct);
                    break;
                default:
                    _logger.LogWarning("Unknown message type {Type}, discarding", envelope.Type);
                    break;
            }

            await client.DeleteMessageAsync(msg.MessageId, msg.PopReceipt, ct);
            _logger.LogInformation("Consumed and persisted {Type} {Id}", envelope.Type, envelope.Id);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to process message {MessageId}", msg.MessageId);
            // Don't delete - message will reappear after visibility timeout for retry
        }
    }

    private static async Task HandleJobCreateAsync(IServiceProvider sp, string payload, CancellationToken ct)
    {
        var cmd = JsonSerializer.Deserialize<JobCreateCommand>(payload)
            ?? throw new InvalidOperationException("Invalid JobCreateCommand payload");
        var jobRepo = sp.GetRequiredService<Domain.Repositories.IJobRepository>();
        var job = new Domain.Entities.Job
        {
            Id = cmd.JobId,
            CustomerId = cmd.CustomerId,
            Description = cmd.Description,
            Budget = cmd.Budget,
            StartDate = cmd.StartDate,
            DueDate = cmd.DueDate
        };
        await jobRepo.CreateAsync(job, ct);
    }

    private static async Task HandleJobOfferCreateAsync(IServiceProvider sp, string payload, CancellationToken ct)
    {
        var cmd = JsonSerializer.Deserialize<JobOfferCreateCommand>(payload)
            ?? throw new InvalidOperationException("Invalid JobOfferCreateCommand payload");
        var offerRepo = sp.GetRequiredService<Domain.Repositories.IJobOfferRepository>();
        var offer = new Domain.Entities.JobOffer
        {
            Id = cmd.OfferId,
            JobId = cmd.JobId,
            ContractorId = cmd.ContractorId,
            Price = cmd.Price,
            CreatedAt = cmd.CreatedAt
        };
        await offerRepo.CreateAsync(offer, ct);
    }

    private static async Task HandleJobOfferAcceptAsync(IServiceProvider sp, string payload, CancellationToken ct)
    {
        var cmd = JsonSerializer.Deserialize<JobOfferAcceptCommand>(payload)
            ?? throw new InvalidOperationException("Invalid JobOfferAcceptCommand payload");
        var jobRepo = sp.GetRequiredService<Domain.Repositories.IJobRepository>();
        var updated = await jobRepo.SetAcceptedOfferAsync(cmd.JobId, cmd.OfferId, ct);
        if (!updated)
            throw new InvalidOperationException($"Job {cmd.JobId} not found when accepting offer");
    }

    private record QueueMessageEnvelope(Guid Id, string Type, string Payload, DateTime CreatedAt);
}
