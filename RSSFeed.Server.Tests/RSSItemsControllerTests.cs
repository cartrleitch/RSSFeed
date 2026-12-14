using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Models;
using RSSFeed.Server.Services;
using System.Net;
using static RSSFeed.Server.Tests.TestHelpers;

namespace RSSFeed.Server.Tests;

[TestClass]
public class RSSItemsControllerTests
{
    const string VideoJson = """
    {"items":[{"id":"abc","snippet":{"title":"T","publishedAt":"2026-01-02T03:04:05Z",
      "thumbnails":{"high":{"url":"h"}}},"contentDetails":{"duration":"PT1M"}}]}
    """;

    static RSSItemsController Create(Data.AppDbContext db, string userId = UserA) =>
        new RSSItemsController(db).AsUser(userId);

    static SoloItemImporter Importer(Data.AppDbContext db, Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        SoloItemImporterTests.Create(db, new StubHandler(respond));

    [TestMethod]
    public async Task Get_ReturnsOnlyItemsFromSubscribedFeeds()
    {
        await using var db = await CreateDbContextAsync();
        var mine = await AddFeedAsync(db, "https://e.com/mine");
        var other = await AddFeedAsync(db, "https://e.com/other", subscriber: UserB);
        await AddItemAsync(db, "a", mine.Id);
        await AddItemAsync(db, "b", other.Id);
        await AddItemAsync(db, "solo");

        var result = await Create(db).GetRSSItem();

        Assert.AreEqual("a", result.Value!.Single().Title);
    }

    [TestMethod]
    public async Task Get_ById_ReturnsOwnSoloItem()
    {
        await using var db = await CreateDbContextAsync();
        var solo = await AddItemAsync(db, "solo");

        var result = await Create(db).GetRSSItem(solo.Id);

        Assert.AreEqual("solo", result.Value!.Title);
    }

    [TestMethod]
    public async Task Get_ById_OtherUsersSoloItem_ReturnsNotFound()
    {
        await using var db = await CreateDbContextAsync();
        var theirs = await AddItemAsync(db, "solo", userId: UserB);

        Assert.IsInstanceOfType<NotFoundResult>((await Create(db).GetRSSItem(theirs.Id)).Result);
    }

    [TestMethod]
    public async Task Get_ById_ItemFromUnsubscribedFeed_ReturnsNotFound()
    {
        await using var db = await CreateDbContextAsync();
        var feed = await AddFeedAsync(db, subscriber: UserB);
        var item = await AddItemAsync(db, "fed", feed.Id);

        Assert.IsInstanceOfType<NotFoundResult>((await Create(db).GetRSSItem(item.Id)).Result);
    }

    [TestMethod]
    public async Task Delete_OwnSoloItem_RemovesIt()
    {
        await using var db = await CreateDbContextAsync();
        var solo = await AddItemAsync(db, "solo");

        var result = await Create(db).DeleteRSSItem(solo.Id);

        Assert.IsInstanceOfType<NoContentResult>(result);
        Assert.AreEqual(0, await db.RSSItems.CountAsync());
    }

    [TestMethod]
    public async Task Delete_OtherUsersSoloItem_ReturnsNotFound()
    {
        await using var db = await CreateDbContextAsync();
        var theirs = await AddItemAsync(db, "solo", userId: UserB);

        Assert.IsInstanceOfType<NotFoundResult>(await Create(db).DeleteRSSItem(theirs.Id));
        Assert.AreEqual(1, await db.RSSItems.CountAsync());
    }

    [TestMethod]
    public async Task Delete_FeedItem_ReturnsNotFound()
    {
        await using var db = await CreateDbContextAsync();
        var feed = await AddFeedAsync(db);
        var item = await AddItemAsync(db, "fed", feed.Id);

        Assert.IsInstanceOfType<NotFoundResult>(await Create(db).DeleteRSSItem(item.Id));
        Assert.AreEqual(1, await db.RSSItems.CountAsync());
    }

    [TestMethod]
    public async Task ImportFromUrl_Returns201_WithItemOwnedByCaller()
    {
        await using var db = await CreateDbContextAsync();
        var tag = await AddTagAsync(db, "Saved");

        var result = await Create(db).ImportFromUrl(
            new RSSItemsController.ImportItemRequest("https://youtu.be/abc", tag.Id),
            Importer(db, _ => Ok(VideoJson)));

        var created = (CreatedAtActionResult)result.Result!;
        var item = (RSSItem)created.Value!;
        Assert.AreEqual("GetRSSItem", created.ActionName);
        Assert.AreEqual("yt:video:abc", item.FeedGuid);
        Assert.AreEqual(UserA, item.UserId);
    }

    [TestMethod]
    public async Task ImportFromUrl_Returns400_ForInvalidUrl()
    {
        await using var db = await CreateDbContextAsync();

        var result = await Create(db).ImportFromUrl(
            new RSSItemsController.ImportItemRequest("https://vimeo.com/1", null),
            Importer(db, _ => Ok(VideoJson)));

        Assert.IsInstanceOfType<BadRequestObjectResult>(result.Result);
    }

    [TestMethod]
    public async Task ImportFromUrl_Returns400_ForUnknownOrForeignTag()
    {
        await using var db = await CreateDbContextAsync();
        var theirs = await AddTagAsync(db, "Theirs", UserB);
        var importer = Importer(db, _ => Ok(VideoJson));

        var unknown = await Create(db).ImportFromUrl(new("https://youtu.be/abc", Guid.NewGuid()), importer);
        var foreign = await Create(db).ImportFromUrl(new("https://youtu.be/abc", theirs.Id), importer);

        Assert.IsInstanceOfType<BadRequestObjectResult>(unknown.Result);
        Assert.IsInstanceOfType<BadRequestObjectResult>(foreign.Result);
    }

    [TestMethod]
    public async Task ImportFromUrl_Returns404_WhenVideoMissing()
    {
        await using var db = await CreateDbContextAsync();

        var result = await Create(db).ImportFromUrl(
            new RSSItemsController.ImportItemRequest("https://youtu.be/abc", null),
            Importer(db, _ => Ok("""{"items":[]}""")));

        Assert.IsInstanceOfType<NotFoundResult>(result.Result);
    }

    [TestMethod]
    public async Task ImportFromUrl_Returns502_WhenYouTubeFails()
    {
        await using var db = await CreateDbContextAsync();

        var result = await Create(db).ImportFromUrl(
            new RSSItemsController.ImportItemRequest("https://youtu.be/abc", null),
            Importer(db, _ => new HttpResponseMessage(HttpStatusCode.Forbidden)));

        Assert.AreEqual(502, ((ObjectResult)result.Result!).StatusCode);
    }
}