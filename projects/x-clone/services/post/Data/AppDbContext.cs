using Microsoft.EntityFrameworkCore;
using PostEntity = Post.Service.Models.Post;
using OutboxMessage = Post.Service.Models.OutboxMessage;

namespace Post.Service.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<PostEntity> Posts => Set<PostEntity>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PostEntity>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Content).HasMaxLength(280);
            entity.HasIndex(p => new { p.AuthorId, p.CreatedAt });
        });

        modelBuilder.Entity<OutboxMessage>(entity =>
        {
            entity.HasKey(m => m.Id);
            entity.HasIndex(m => m.PublishedAt);
        });
    }
}
