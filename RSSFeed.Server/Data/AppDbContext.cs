using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Models;

namespace RSSFeed.Server.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<RSSItem> RSSItems => Set<RSSItem>();
    public DbSet<Feed> Feeds => Set<Feed>();

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<RSSItemTag> RSSItemTags => Set<RSSItemTag>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RSSItem>().HasIndex(f => new { f.FeedId, f.FeedGuid }).IsUnique();

        modelBuilder.Entity<Tag>().HasIndex(t => t.Name).IsUnique();
        modelBuilder.Entity<Tag>().HasData(new Tag { Id = 1, Name = "Saved for later" });

        modelBuilder.Entity<RSSItemTag>(e =>
        {
            e.HasIndex(t => new { t.RSSItemId, t.TagId }).IsUnique();
            e.HasOne<RSSItem>().WithMany().HasForeignKey(t => t.RSSItemId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Tag>().WithMany().HasForeignKey(t => t.TagId).OnDelete(DeleteBehavior.Cascade);
        }
        );

    }

}