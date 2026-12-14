using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Data;
using RSSFeed.Server.Models;
using static RSSFeed.Server.Tests.TestHelpers;

[TestClass]
public class RSSItemTagsControllerTests
{
    static RSSItemTagsController Sut(AppDbContext db, string userId = UserA) =>
        new RSSItemTagsController(db).AsUser(userId);

    [TestMethod]
    public async Task Delete_LastTagOnSoloItem_DeletesItem()
    {
        await using var db = await CreateDbContextAsync();
        var tag = await AddTagAsync(db, "Saved");
        var item = await AddItemAsync(db, "solo");
        var link = await AddItemTagAsync(db, item.Id, tag.Id);

        var result = await Sut(db).DeleteRSSItemTag(link.Id);

        Assert.IsInstanceOfType<NoContentResult>(result);
        Assert.AreEqual(0, await db.RSSItems.CountAsync());
        Assert.AreEqual(0, await db.RSSItemTags.CountAsync());
    }

    [TestMethod]
    public async Task Delete_SoloItemWithOtherTags_RemovesOnlyTheTag()
    {
        await using var db = await CreateDbContextAsync();
        var saved = await AddTagAsync(db, "Saved");
        var other = await AddTagAsync(db, "Other");
        var item = await AddItemAsync(db, "solo");
        var savedLink = await AddItemTagAsync(db, item.Id, saved.Id);
        await AddItemTagAsync(db, item.Id, other.Id);

        await Sut(db).DeleteRSSItemTag(savedLink.Id);

        Assert.AreEqual(1, await db.RSSItems.CountAsync());
        Assert.AreEqual(other.Id, (await db.RSSItemTags.SingleAsync()).TagId);
    }

    [TestMethod]
    public async Task Delete_LastTagOnFeedItem_KeepsItem()
    {
        await using var db = await CreateDbContextAsync();
        var feed = await AddFeedAsync(db);
        var tag = await AddTagAsync(db, "Saved");
        var item = await AddItemAsync(db, "fed", feed.Id);
        var link = await AddItemTagAsync(db, item.Id, tag.Id);

        await Sut(db).DeleteRSSItemTag(link.Id);

        Assert.AreEqual(1, await db.RSSItems.CountAsync());
        Assert.AreEqual(0, await db.RSSItemTags.CountAsync());
    }

    [TestMethod]
    public async Task Delete_UnknownId_ReturnsNotFound()
    {
        await using var db = await CreateDbContextAsync();

        Assert.IsInstanceOfType<NotFoundResult>(await Sut(db).DeleteRSSItemTag(999));
    }

    [TestMethod]
    public async Task Delete_OtherUsersLink_ReturnsNotFound_AndKeepsEverything()
    {
        await using var db = await CreateDbContextAsync();
        var theirTag = await AddTagAsync(db, "Saved", UserB);
        var item = await AddItemAsync(db, "solo", userId: UserB);
        var link = await AddItemTagAsync(db, item.Id, theirTag.Id);

        var result = await Sut(db).DeleteRSSItemTag(link.Id);

        Assert.IsInstanceOfType<NotFoundResult>(result);
        Assert.AreEqual(1, await db.RSSItems.CountAsync());
        Assert.AreEqual(1, await db.RSSItemTags.CountAsync());
    }

    [TestMethod]
    public async Task Post_LinksOwnTagToVisibleItem()
    {
        await using var db = await CreateDbContextAsync();
        var tag = await AddTagAsync(db, "Saved");
        var feed = await AddFeedAsync(db);
        var item = await AddItemAsync(db, "fed", feed.Id);

        var result = await Sut(db).PostRSSItemTag(new RSSItemTag { RSSItemId = item.Id, TagId = tag.Id });

        Assert.IsInstanceOfType<CreatedAtActionResult>(result.Result);
        Assert.AreEqual(1, await db.RSSItemTags.CountAsync());
    }

    [TestMethod]
    public async Task Post_ExistingLink_ReturnsItWithoutDuplicating()
    {
        await using var db = await CreateDbContextAsync();
        var tag = await AddTagAsync(db, "Saved");
        var item = await AddItemAsync(db, "solo");
        var existing = await AddItemTagAsync(db, item.Id, tag.Id);

        var result = await Sut(db).PostRSSItemTag(new RSSItemTag { RSSItemId = item.Id, TagId = tag.Id });

        Assert.AreEqual(existing.Id, result.Value!.Id);
        Assert.AreEqual(1, await db.RSSItemTags.CountAsync());
    }

    [TestMethod]
    public async Task Post_OtherUsersTag_ReturnsNotFound()
    {
        await using var db = await CreateDbContextAsync();
        var theirTag = await AddTagAsync(db, "Theirs", UserB);
        var item = await AddItemAsync(db, "solo");

        var result = await Sut(db).PostRSSItemTag(new RSSItemTag { RSSItemId = item.Id, TagId = theirTag.Id });

        Assert.IsInstanceOfType<NotFoundResult>(result.Result);
        Assert.AreEqual(0, await db.RSSItemTags.CountAsync());
    }

    [TestMethod]
    public async Task Post_ItemFromUnsubscribedFeed_ReturnsNotFound()
    {
        await using var db = await CreateDbContextAsync();
        var tag = await AddTagAsync(db, "Saved");
        var feed = await AddFeedAsync(db, subscriber: UserB);
        var item = await AddItemAsync(db, "fed", feed.Id);

        var result = await Sut(db).PostRSSItemTag(new RSSItemTag { RSSItemId = item.Id, TagId = tag.Id });

        Assert.IsInstanceOfType<NotFoundResult>(result.Result);
    }

    [TestMethod]
    public async Task Post_OtherUsersSoloItem_ReturnsNotFound()
    {
        await using var db = await CreateDbContextAsync();
        var tag = await AddTagAsync(db, "Saved");
        var item = await AddItemAsync(db, "solo", userId: UserB);

        var result = await Sut(db).PostRSSItemTag(new RSSItemTag { RSSItemId = item.Id, TagId = tag.Id });

        Assert.IsInstanceOfType<NotFoundResult>(result.Result);
    }

    [TestMethod]
    public async Task GetByTagId_OtherUsersTag_ReturnsNotFound()
    {
        await using var db = await CreateDbContextAsync();
        var theirTag = await AddTagAsync(db, "Theirs", UserB);
        var item = await AddItemAsync(db, "solo", userId: UserB);
        await AddItemTagAsync(db, item.Id, theirTag.Id);

        Assert.IsInstanceOfType<NotFoundResult>((await Sut(db).GetRSSItemTagsByTagId(theirTag.Id)).Result);
    }

    [TestMethod]
    public async Task GetRSSItemsByTagId_ReturnsOnlyVisibleItems_NewestFirst()
    {
        await using var db = await CreateDbContextAsync();
        var tag = await AddTagAsync(db, "Saved");
        var mine = await AddFeedAsync(db, "https://e.com/mine");
        var notMine = await AddFeedAsync(db, "https://e.com/other", subscriber: UserB);
        var older = await AddItemAsync(db, "older", pubDate: new DateTime(2026, 1, 1));
        var newer = await AddItemAsync(db, "newer", mine.Id, pubDate: new DateTime(2026, 2, 1));
        var hidden = await AddItemAsync(db, "hidden", notMine.Id);
        foreach (var i in new[] { older, newer, hidden }) await AddItemTagAsync(db, i.Id, tag.Id);

        var items = (await Sut(db).GetRSSItemsByTagId(tag.Id)).Value!.Select(i => i.Title).ToList();

        CollectionAssert.AreEqual(new[] { "newer", "older" }, items);
    }
}