namespace Post.Service.Models;

public class Post
{
    public Guid Id { get; set; }
    public Guid AuthorId { get; set; }
    public required string Content { get; set; }
    public DateTime CreatedAt { get; set; }
}
