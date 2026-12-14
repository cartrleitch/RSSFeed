using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Models;
using RSSFeed.Server.Tests;

[TestClass]
public class RSSItemTagsControllerTests
{
    [TestMethod]
    public async Task Delete_LastTagOnSoloItem_DeletesItem()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var item = await TestHelpers.AddItemAsync(db, "solo");
        var link = await TestHelpers.AddItemTagAsync(db, item.Id, 1);

        var result = await new RSSItemTagsController(db).DeleteRSSItemTag(link.Id);

        Assert.IsInstanceOfType<NoContentResult>(result);
        Assert.AreEqual(0, await db.RSSItems.CountAsync());
        Assert.AreEqual(0, await db.RSSItemTags.CountAsync());
    }

    [TestMethod]
    public async Task Delete_SoloItemWithOtherTags_RemovesOnlyTheTag()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var other = new Tag { Name = "Other", UserId = "User" };
        db.Tags.Add(other); await db.SaveChangesAsync();
        var item = await TestHelpers.AddItemAsync(db, "solo");
        var saved = await TestHelpers.AddItemTagAsync(db, item.Id, 1);
        await TestHelpers.AddItemTagAsync(db, item.Id, other.Id);

        await new RSSItemTagsController(db).DeleteRSSItemTag(saved.Id);

        Assert.AreEqual(1, await db.RSSItems.CountAsync());
        var remaining = await db.RSSItemTags.SingleAsync();
        Assert.AreEqual(other.Id, remaining.TagId);
    }

    [TestMethod]
    public async Task Delete_LastTagOnFeedItem_KeepsItem()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var feed = new Feed { Link = "https://example.com/feed.xml" };
        db.Feeds.Add(feed); await db.SaveChangesAsync();
        var item = await TestHelpers.AddItemAsync(db, "fed", feed.Id);
        var link = await TestHelpers.AddItemTagAsync(db, item.Id, 1);

        await new RSSItemTagsController(db).DeleteRSSItemTag(link.Id);

        Assert.AreEqual(1, await db.RSSItems.CountAsync());
        Assert.AreEqual(0, await db.RSSItemTags.CountAsync());
    }

    [TestMethod]
    public async Task Delete_UnknownId_ReturnsNotFound()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();

        var result = await new RSSItemTagsController(db).DeleteRSSItemTag(999);

        Assert.IsInstanceOfType<NotFoundResult>(result);
    }
}