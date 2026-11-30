using Microsoft.EntityFrameworkCore;
using PostEntity = Post.Service.Models.Post;

namespace Post.Service.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<PostEntity> Posts => Set<PostEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<PostEntity>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Content).HasMaxLength(280);
            entity.HasIndex(p => new { p.AuthorId, p.CreatedAt });
        });
    }
}
