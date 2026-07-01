using Microsoft.EntityFrameworkCore;
using RabbitMqDemo.Models;

namespace RabbitMqDemo.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Article> Articles => Set<Article>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Article>(entity =>
        {
            entity.HasIndex(a => a.Url).IsUnique();
            entity.Property(a => a.Content).HasColumnType("longtext");
            entity.Property(a => a.Title).HasMaxLength(500);
            entity.Property(a => a.Description).HasMaxLength(1000);
            entity.Property(a => a.Url).HasMaxLength(500);
        });
    }
}
