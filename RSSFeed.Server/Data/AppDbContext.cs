using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Models;

namespace RSSFeed.Server.Data;

public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public DbSet<RSSFeed.Server.Models.UserFeed> UserFeed { get; set; } = default!;
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }
    public DbSet<RSSItem> RSSItems => Set<RSSItem>();
    public DbSet<Feed> Feeds => Set<Feed>();

    public DbSet<Tag> Tags => Set<Tag>();

    public DbSet<RSSItemTag> RSSItemTags => Set<RSSItemTag>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<RSSItem>().HasIndex(i => new { i.FeedId, i.FeedGuid }).IsUnique();
        modelBuilder.Entity<RSSItem>().HasIndex(i => new { i.UserId, i.FeedGuid}).IsUnique().HasFilter("\"FeedId\" IS NULL");
        modelBuilder.Entity<RSSItem>().HasOne<ApplicationUser>().WithMany()
        .HasForeignKey(i => i.UserId).OnDelete(DeleteBehavior.Cascade);

        modelBuilder.Entity<Tag>().HasOne<ApplicationUser>().WithMany()
        .HasForeignKey(t => t.UserId).OnDelete(DeleteBehavior.Cascade);
        modelBuilder.Entity<Tag>().HasIndex(t => new { t.UserId, t.Name }).IsUnique();
        //modelBuilder.Entity<Tag>().HasData(new Tag { Id = 1, Name = "Saved", UserId = "system" });

        modelBuilder.Entity<RSSItemTag>(e =>
        {
            e.HasIndex(t => new { t.RSSItemId, t.TagId }).IsUnique();
            e.HasOne<RSSItem>().WithMany().HasForeignKey(t => t.RSSItemId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne<Tag>().WithMany().HasForeignKey(t => t.TagId).OnDelete(DeleteBehavior.Cascade);
        }
        );

    }

}