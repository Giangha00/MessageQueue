using Microsoft.EntityFrameworkCore;
using RabbitMqDemo.Models;

namespace RabbitMqDemo.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Article> Articles => Set<Article>();
}
