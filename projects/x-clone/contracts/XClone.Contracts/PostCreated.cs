namespace XClone.Contracts;

public record PostCreated(Guid PostId, Guid AuthorId, string Content, DateTime CreatedAt);
