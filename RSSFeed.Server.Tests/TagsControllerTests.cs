using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Data;
using RSSFeed.Server.Models;
using RSSFeed.Server.Tests;

[TestClass]
public class TagsControllerTests
{
    static async Task<Tag> AddTagAsync(AppDbContext db, string name)
    {
        var tag = new Tag { Name = name, UserId = "User" };
        db.Tags.Add(tag); await db.SaveChangesAsync();
        return tag;
    }

    [TestMethod]
    public async Task DeleteTag_DeletesSoloItems_WhoseOnlyTagIsDeleted()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var tag = await AddTagAsync(db, "Doomed");
        var item = await TestHelpers.AddItemAsync(db, "solo");
        await TestHelpers.AddItemTagAsync(db, item.Id, tag.Id);

        var result = await new TagsController(db).DeleteTag(tag.Id);

        Assert.IsInstanceOfType<NoContentResult>(result);
        Assert.AreEqual(0, await db.RSSItems.CountAsync());
        Assert.IsFalse(await db.Tags.AnyAsync(t => t.Id == tag.Id));
    }

    [TestMethod]
    public async Task DeleteTag_KeepsSoloItems_ThatHaveAnotherTag()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var tag = await AddTagAsync(db, "Doomed");
        var item = await TestHelpers.AddItemAsync(db, "solo");
        await TestHelpers.AddItemTagAsync(db, item.Id, tag.Id);
        await TestHelpers.AddItemTagAsync(db, item.Id, 1);

        await new TagsController(db).DeleteTag(tag.Id);

        Assert.AreEqual(1, await db.RSSItems.CountAsync());
        Assert.AreEqual(1, await db.RSSItemTags.CountAsync(t => t.RSSItemId == item.Id && t.TagId == 1));
    }

    [TestMethod]
    public async Task DeleteTag_KeepsFeedItems()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var feed = new Feed { Link = "https://example.com/feed.xml" };
        db.Feeds.Add(feed); await db.SaveChangesAsync();
        var tag = await AddTagAsync(db, "Doomed");
        var item = await TestHelpers.AddItemAsync(db, "fed", feed.Id);
        await TestHelpers.AddItemTagAsync(db, item.Id, tag.Id);

        await new TagsController(db).DeleteTag(tag.Id);

        Assert.AreEqual(1, await db.RSSItems.CountAsync());
    }

    [TestMethod]
    public async Task DeleteTag_DoesNotTouchUnrelatedUntaggedSoloItems()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var tag = await AddTagAsync(db, "Doomed");
        await TestHelpers.AddItemAsync(db, "unrelated");

        await new TagsController(db).DeleteTag(tag.Id);

        Assert.AreEqual(1, await db.RSSItems.CountAsync());
    }

    [TestMethod]
    public async Task DeleteTag_UnknownId_ReturnsNotFound()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();

        var result = await new TagsController(db).DeleteTag(999);

        Assert.IsInstanceOfType<NotFoundResult>(result);
    }
}