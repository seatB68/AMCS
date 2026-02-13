using AMCS.Infrastructure.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace AMCS.Infrastructure.Data;

/// <summary>Background service that processes outbox messages. Polls for unprocessed messages and publishes them to the queue.</summary>
public sealed class OutboxProcessor : Microsoft.Extensions.Hosting.BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<OutboxProcessor> _logger;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);

    public OutboxProcessor(IServiceScopeFactory scopeFactory, ILogger<OutboxProcessor> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ProcessPendingAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Outbox processor error");
            }

            await Task.Delay(PollInterval, stoppingToken);
        }
    }

    private async Task ProcessPendingAsync(CancellationToken ct)
    {
        await using var scope = _scopeFactory.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<MarketplaceDbContext>();

        var pending = await db.OutboxMessages
            .Where(m => m.ProcessedAt == null)
            .OrderBy(m => m.CreatedAt)
            .Take(20)
            .ToListAsync(ct);

        var publisher = scope.ServiceProvider.GetRequiredService<IOutboxQueuePublisher>();

        foreach (var msg in pending)
        {
            try
            {
                await publisher.PublishAsync(msg, ct);
                _logger.LogInformation("Outbox: {Type} {Id} published to queue", msg.Type, msg.Id);
                msg.ProcessedAt = DateTime.UtcNow;
            }
            catch (Exception ex)
            {
                msg.Error = ex.Message;
                msg.ProcessedAt = DateTime.UtcNow;
                _logger.LogError(ex, "Outbox processing failed for {Id}", msg.Id);
            }
        }

        if (pending.Count > 0)
            await db.SaveChangesAsync(ct);
    }
}
