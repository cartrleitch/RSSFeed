using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Models;

namespace RSSFeed.Server.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<RSSItem> RSSItems => Set<RSSItem>();
    public DbSet<Feed> Feeds => Set<Feed>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RSSItem>().HasIndex(f => new { f.FeedId, f.FeedGuid }).IsUnique();
    }

}