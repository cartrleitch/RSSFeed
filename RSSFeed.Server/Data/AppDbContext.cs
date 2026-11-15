using Microsoft.EntityFrameworkCore;

namespace RSSFeed.Server.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Feed> Feeds => Set<Feed>();
}

public class Feed
{
    public int Id { get; set; }
    public required string Url { get; set; }
    public string? Title { get; set; }
}