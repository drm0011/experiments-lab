using System.Text;
using Post.Service.Models;
using RabbitMQ.Client;

namespace Post.Service.Outbox;

public class RabbitMqOutboxPublisher(IConfiguration configuration) : IOutboxPublisher
{
    public async Task PublishAsync(IReadOnlyList<OutboxMessage> messages, CancellationToken cancellationToken)
    {
        string host = configuration["RabbitMq:Host"] ?? "localhost";
        string exchange = configuration["RabbitMq:Exchange"] ?? "xclone.events";

        ConnectionFactory factory = new() { HostName = host };
        await using IConnection connection = await factory.CreateConnectionAsync(cancellationToken);
        await using IChannel channel = await connection.CreateChannelAsync(cancellationToken: cancellationToken);
        await channel.ExchangeDeclareAsync(
            exchange, ExchangeType.Topic, durable: true, autoDelete: false, cancellationToken: cancellationToken);

        foreach (OutboxMessage message in messages)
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
        }
    }
}
