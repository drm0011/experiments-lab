namespace Post.Service.Contracts;

public record PostResponse(Guid Id, Guid AuthorId, string Content, DateTime CreatedAt);
