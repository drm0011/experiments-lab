using Microsoft.EntityFrameworkCore;
using Post.Service.Data;
using Post.Service.Models;

namespace Post.Service.Outbox;

public class OutboxRelay(
    IServiceScopeFactory scopeFactory,
    IOutboxPublisher publisher,
    TimeProvider timeProvider,
    ILogger<OutboxRelay> logger) : BackgroundService
{
    public const int BatchSize = 20;
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(2);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await PublishPendingAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                logger.LogWarning(exception, "Outbox relay pass failed; will retry");
            }

            try
            {
                await Task.Delay(PollInterval, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    /// <summary>
    /// One relay pass: publishes the oldest pending messages (at most <see cref="BatchSize"/>)
    /// and only then marks them as published. If publishing throws, nothing is marked, so the
    /// batch is retried on the next pass (at-least-once delivery).
    /// </summary>
    /// <returns>The number of messages published in this pass.</returns>
    public async Task<int> PublishPendingAsync(CancellationToken cancellationToken)
    {
        using IServiceScope scope = scopeFactory.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        List<OutboxMessage> pending = await db.OutboxMessages
            .Where(m => m.PublishedAt == null)
            .OrderBy(m => m.CreatedAt)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        if (pending.Count == 0)
        {
            return 0;
        }

        await publisher.PublishAsync(pending, cancellationToken);

        DateTime publishedAt = timeProvider.GetUtcNow().UtcDateTime;
        foreach (OutboxMessage message in pending)
        {
            message.PublishedAt = publishedAt;
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Published {Count} outbox message(s)", pending.Count);
        return pending.Count;
    }
}
