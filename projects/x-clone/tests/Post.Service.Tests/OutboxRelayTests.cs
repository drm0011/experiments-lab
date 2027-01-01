using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Post.Service.Contracts;
using Post.Service.Data;
using Post.Service.Models;
using Post.Service.Outbox;
using Post.Service.Services;
using XClone.Contracts;
using Xunit;
using PostEntity = Post.Service.Models.Post;

namespace Post.Service.Tests;

/// <summary>Records what the relay hands to the broker; can be told to fail.</summary>
internal sealed class FakeOutboxPublisher : IOutboxPublisher
{
    public List<OutboxMessage> Published { get; } = [];
    public int Calls { get; private set; }
    public bool Fail { get; set; }

    public Task PublishAsync(IReadOnlyList<OutboxMessage> messages, CancellationToken cancellationToken)
    {
        Calls++;
        if (Fail)
        {
            throw new InvalidOperationException("broker unavailable");
        }

        Published.AddRange(messages);
        return Task.CompletedTask;
    }
}

public class OutboxRelayTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 12, 17, 12, 0, 0, TimeSpan.Zero);

    private readonly ServiceProvider _services;
    private readonly FakeOutboxPublisher _publisher = new();
    private readonly OutboxRelay _relay;

    public OutboxRelayTests()
    {
        string databaseName = Guid.NewGuid().ToString();
        ServiceCollection collection = new();
        collection.AddDbContext<AppDbContext>(options => options.UseInMemoryDatabase(databaseName));
        _services = collection.BuildServiceProvider();

        _relay = new OutboxRelay(
            _services.GetRequiredService<IServiceScopeFactory>(),
            _publisher,
            new FixedTimeProvider(FixedNow),
            NullLogger<OutboxRelay>.Instance);
    }

    private AppDbContext NewDbContext() => _services.CreateScope().ServiceProvider.GetRequiredService<AppDbContext>();

    private async Task SeedAsync(params OutboxMessage[] messages)
    {
        AppDbContext db = NewDbContext();
        db.OutboxMessages.AddRange(messages);
        await db.SaveChangesAsync();
    }

    private static OutboxMessage Message(DateTime createdAt, DateTime? publishedAt = null) => new()
    {
        Id = Guid.NewGuid(),
        EventType = nameof(PostCreated),
        RoutingKey = "post.created",
        Payload = "{}",
        CreatedAt = createdAt,
        PublishedAt = publishedAt
    };

    private static DateTime Minute(int minute) => new(2026, 12, 17, 11, minute, 0, DateTimeKind.Utc);

    [Fact]
    public async Task Publishes_pending_messages_oldest_first_and_marks_them_published()
    {
        OutboxMessage newer = Message(Minute(2));
        OutboxMessage older = Message(Minute(1));
        await SeedAsync(newer, older);

        int published = await _relay.PublishPendingAsync(CancellationToken.None);

        Assert.Equal(2, published);
        Assert.Equal([older.Id, newer.Id], _publisher.Published.Select(m => m.Id));
        Assert.All(NewDbContext().OutboxMessages, m => Assert.Equal(FixedNow.UtcDateTime, m.PublishedAt));
    }

    [Fact]
    public async Task Skips_messages_that_are_already_published()
    {
        OutboxMessage alreadyPublished = Message(Minute(1), publishedAt: Minute(1));
        OutboxMessage pending = Message(Minute(2));
        await SeedAsync(alreadyPublished, pending);

        await _relay.PublishPendingAsync(CancellationToken.None);

        OutboxMessage only = Assert.Single(_publisher.Published);
        Assert.Equal(pending.Id, only.Id);
    }

    [Fact]
    public async Task Does_not_call_the_broker_when_nothing_is_pending()
    {
        await SeedAsync(Message(Minute(1), publishedAt: Minute(1)));

        int published = await _relay.PublishPendingAsync(CancellationToken.None);

        Assert.Equal(0, published);
        Assert.Equal(0, _publisher.Calls);
    }

    [Fact]
    public async Task Publishes_at_most_one_batch_per_pass()
    {
        int total = OutboxRelay.BatchSize + 5;
        await SeedAsync(Enumerable.Range(0, total).Select(i => Message(Minute(0).AddSeconds(i))).ToArray());

        int firstPass = await _relay.PublishPendingAsync(CancellationToken.None);
        int secondPass = await _relay.PublishPendingAsync(CancellationToken.None);

        Assert.Equal(OutboxRelay.BatchSize, firstPass);
        Assert.Equal(5, secondPass);
        Assert.Equal(total, _publisher.Published.Select(m => m.Id).Distinct().Count());
    }

    [Fact]
    public async Task Keeps_messages_pending_when_the_broker_fails_and_retries_them_next_pass()
    {
        OutboxMessage message = Message(Minute(1));
        await SeedAsync(message);
        _publisher.Fail = true;

        await Assert.ThrowsAsync<InvalidOperationException>(() => _relay.PublishPendingAsync(CancellationToken.None));
        Assert.Null(NewDbContext().OutboxMessages.Single().PublishedAt);

        _publisher.Fail = false;
        int published = await _relay.PublishPendingAsync(CancellationToken.None);

        Assert.Equal(1, published);
        Assert.Equal(message.Id, Assert.Single(_publisher.Published).Id);
        Assert.NotNull(NewDbContext().OutboxMessages.Single().PublishedAt);
    }

    [Fact]
    public async Task A_created_post_reaches_the_broker_as_a_PostCreated_event()
    {
        PostService posts = new(NewDbContext(), new FixedTimeProvider(FixedNow));
        Guid authorId = Guid.NewGuid();
        PostEntity post = await posts.CreateAsync(authorId, new CreatePostRequest("hello outbox"));

        await _relay.PublishPendingAsync(CancellationToken.None);

        OutboxMessage sent = Assert.Single(_publisher.Published);
        Assert.Equal(nameof(PostCreated), sent.EventType);
        Assert.Equal("post.created", sent.RoutingKey);
        PostCreated? payload = JsonSerializer.Deserialize<PostCreated>(sent.Payload);
        Assert.NotNull(payload);
        Assert.Equal(post.Id, payload.PostId);
        Assert.Equal(authorId, payload.AuthorId);
        Assert.Equal("hello outbox", payload.Content);
    }
}
