using Microsoft.EntityFrameworkCore;
using Post.Service.Contracts;
using Post.Service.Data;
using Post.Service.Exceptions;
using Post.Service.Services;
using Xunit;
using PostEntity = Post.Service.Models.Post;

namespace Post.Service.Tests;

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}

public class PostServiceTests
{
    private static readonly DateTimeOffset FixedNow = new(2026, 11, 30, 10, 0, 0, TimeSpan.Zero);

    private static AppDbContext NewDbContext()
    {
        DbContextOptions<AppDbContext> options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new AppDbContext(options);
    }

    private static PostService NewService(AppDbContext db)
        => new(db, new FixedTimeProvider(FixedNow));

    [Fact]
    public async Task Create_persists_trimmed_post_with_injected_timestamp()
    {
        AppDbContext db = NewDbContext();
        PostService service = NewService(db);
        Guid authorId = Guid.NewGuid();

        PostEntity post = await service.CreateAsync(authorId, new CreatePostRequest("  hello world  "));

        Assert.Equal("hello world", post.Content);
        Assert.Equal(authorId, post.AuthorId);
        Assert.Equal(FixedNow.UtcDateTime, post.CreatedAt);
        Assert.Single(db.Posts);
    }

    [Fact]
    public async Task Create_writes_an_outbox_message_with_the_post()
    {
        AppDbContext db = NewDbContext();
        PostService service = NewService(db);

        PostEntity post = await service.CreateAsync(Guid.NewGuid(), new CreatePostRequest("outbox me"));

        Post.Service.Models.OutboxMessage message = Assert.Single(db.OutboxMessages);
        Assert.Equal("PostCreated", message.EventType);
        Assert.Equal("post.created", message.RoutingKey);
        Assert.Null(message.PublishedAt);
        Assert.Contains(post.Id.ToString(), message.Payload);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Create_rejects_empty_content(string content)
    {
        AppDbContext db = NewDbContext();
        PostService service = NewService(db);

        await Assert.ThrowsAsync<PostValidationException>(() =>
            service.CreateAsync(Guid.NewGuid(), new CreatePostRequest(content)));
    }

    [Fact]
    public async Task Create_rejects_content_over_280_characters()
    {
        AppDbContext db = NewDbContext();
        PostService service = NewService(db);

        await Assert.ThrowsAsync<PostValidationException>(() =>
            service.CreateAsync(Guid.NewGuid(), new CreatePostRequest(new string('a', 281))));
    }

    [Fact]
    public async Task List_returns_only_the_authors_posts_newest_first()
    {
        AppDbContext db = NewDbContext();
        Guid alice = Guid.NewGuid();
        Guid bob = Guid.NewGuid();

        PostService aliceService = new(db, new FixedTimeProvider(FixedNow.AddMinutes(-5)));
        await aliceService.CreateAsync(alice, new CreatePostRequest("older"));

        PostService newerService = new(db, new FixedTimeProvider(FixedNow));
        await newerService.CreateAsync(alice, new CreatePostRequest("newer"));
        await newerService.CreateAsync(bob, new CreatePostRequest("bob's post"));

        List<PostResponse> alicePosts = await NewService(db).ListByAuthorAsync(alice);

        Assert.Equal(2, alicePosts.Count);
        Assert.Equal("newer", alicePosts[0].Content);
        Assert.Equal("older", alicePosts[1].Content);
    }
}
