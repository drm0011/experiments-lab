using System.Text;
using Microsoft.EntityFrameworkCore;
using Post.Service.Data;
using Post.Service.Models;
using RabbitMQ.Client;

namespace Post.Service.Outbox;

public class OutboxRelay(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<OutboxRelay> logger) : BackgroundService
{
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

    private async Task PublishPendingAsync(CancellationToken cancellationToken)
    {
        using IServiceScope scope = scopeFactory.CreateScope();
        AppDbContext db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        List<OutboxMessage> pending = await db.OutboxMessages
            .Where(m => m.PublishedAt == null)
            .OrderBy(m => m.CreatedAt)
            .Take(20)
            .ToListAsync(cancellationToken);

        if (pending.Count == 0)
        {
            return;
        }

        string host = configuration["RabbitMq:Host"] ?? "localhost";
        string exchange = configuration["RabbitMq:Exchange"] ?? "xclone.events";

        ConnectionFactory factory = new() { HostName = host };
        await using IConnection connection = await factory.CreateConnectionAsync(cancellationToken);
        await using IChannel channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
        await channel.ExchangeDeclareAsync(
            exchange, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: cancellationToken);

        foreach (OutboxMessage message in pending)
        {
            BasicProperties properties = new()
            {
                DeliveryMode = DeliveryModes.Persistent,
                ContentType = "application/json",
                Type = message.EventType
            };

            await channel.BasicPublishAsync(
                exchange,
                message.RoutingKey,
                mandatory: false,
                basicProperties: properties,
                body: Encoding.UTF8.GetBytes(message.Payload),
                cancellationToken: cancellationToken);

            message.PublishedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Published {Count} outbox message(s)", pending.Count);
    }
}
