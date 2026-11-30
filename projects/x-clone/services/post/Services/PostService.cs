using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Post.Service.Contracts;
using Post.Service.Data;
using Post.Service.Exceptions;
using Post.Service.Models;
using XClone.Contracts;
using PostEntity = Post.Service.Models.Post;

namespace Post.Service.Services;

public class PostService(AppDbContext dbContext, TimeProvider timeProvider)
{
    public async Task<PostEntity> CreateAsync(Guid authorId, CreatePostRequest request, CancellationToken cancellationToken = default)
    {
        string content = request.Content?.Trim() ?? string.Empty;

        if (content.Length is < 1 or > 280)
        {
            throw new PostValidationException("Post content must be between 1 and 280 characters.");
        }

        PostEntity post = new()
        {
            Id = Guid.NewGuid(),
            AuthorId = authorId,
            Content = content,
            CreatedAt = timeProvider.GetUtcNow().UtcDateTime
        };

        PostCreated payload = new(post.Id, post.AuthorId, post.Content, post.CreatedAt);
        OutboxMessage outbox = new()
        {
            Id = Guid.NewGuid(),
            EventType = nameof(PostCreated),
            RoutingKey = "post.created",
            Payload = JsonSerializer.Serialize(payload),
            CreatedAt = post.CreatedAt
        };

        dbContext.Posts.Add(post);
        dbContext.OutboxMessages.Add(outbox);
        await dbContext.SaveChangesAsync(cancellationToken);

        return post;
    }

    public async Task<List<PostResponse>> ListByAuthorAsync(Guid authorId, CancellationToken cancellationToken = default)
    {
        return await dbContext.Posts
            .AsNoTracking()
            .Where(p => p.AuthorId == authorId)
            .OrderByDescending(p => p.CreatedAt)
            .Select(p => new PostResponse(p.Id, p.AuthorId, p.Content, p.CreatedAt))
            .ToListAsync(cancellationToken);
    }
}
