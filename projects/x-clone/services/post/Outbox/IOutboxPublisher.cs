using Post.Service.Models;

namespace Post.Service.Outbox;

/// <summary>
/// Sends a batch of outbox messages to the message broker.
/// Must throw if any message could not be published, so the relay leaves the whole batch pending.
/// </summary>
public interface IOutboxPublisher
{
    Task PublishAsync(IReadOnlyList<OutboxMessage> messages, CancellationToken cancellationToken);
}
