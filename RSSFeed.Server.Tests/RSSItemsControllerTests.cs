using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RSSFeed.Server.Models;
using RSSFeed.Server.Services;
using System.Net;

namespace RSSFeed.Server.Tests;

[TestClass]
public class RSSItemsControllerTests
{
    const string VideoJson = """
    {"items":[{"id":"abc","snippet":{"title":"T","publishedAt":"2026-01-02T03:04:05Z",
      "thumbnails":{"high":{"url":"h"}}},"contentDetails":{"duration":"PT1M"}}]}
    """;
    const string UserId = "user";

    static RSSItemsController Create(Data.AppDbContext db) =>
        new(db) { ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() } };

    static SoloItemImporter Importer(Data.AppDbContext db, Func<HttpRequestMessage, HttpResponseMessage> respond) =>
        SoloItemImporterTests.Create(db, new StubHandler(respond));

    [TestMethod]
    public async Task Get_ExcludesStandaloneItems()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var feed = new Feed { Link = "https://e.com/f" };
        db.Feeds.Add(feed);
        await db.SaveChangesAsync();
        db.RSSItems.AddRange(
            new RSSItem { FeedId = feed.Id, FeedGuid = "a", Title = "in feed", Link = "l" },
            new RSSItem { FeedId = null, FeedGuid = "b", Title = "solo", Link = "l" });
        await db.SaveChangesAsync();

        var result = await Create(db).GetRSSItem();

        Assert.AreEqual("in feed", result.Value!.Single().Title);
    }

    [TestMethod]
    public async Task Get_ById_ReturnsStandaloneItem()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var solo = new RSSItem { FeedId = null, FeedGuid = "b", Title = "solo", Link = "l" };
        db.RSSItems.Add(solo);
        await db.SaveChangesAsync();

        var result = await Create(db).GetRSSItem(solo.Id);

        Assert.AreEqual("solo", result.Value!.Title);
    }

    [TestMethod]
    public async Task ImportFromUrl_Returns201_WithItem()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();

        var result = await Create(db).ImportFromUrl(
            new RSSItemsController.ImportItemRequest("https://youtu.be/abc", 1),
            Importer(db, _ => TestHelpers.Ok(VideoJson)));

        var created = (CreatedAtActionResult)result.Result!;
        Assert.AreEqual("GetRSSItem", created.ActionName);
        Assert.AreEqual("yt:video:abc", ((RSSItem)created.Value!).FeedGuid);
    }

    [TestMethod]
    public async Task ImportFromUrl_Returns400_ForInvalidUrl()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();

        var result = await Create(db).ImportFromUrl(
            new RSSItemsController.ImportItemRequest("https://vimeo.com/1", null),
            Importer(db, _ => TestHelpers.Ok(VideoJson)));

        Assert.IsInstanceOfType<BadRequestObjectResult>(result.Result);
    }

    [TestMethod]
    public async Task ImportFromUrl_Returns404_WhenVideoMissing()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();

        var result = await Create(db).ImportFromUrl(
            new RSSItemsController.ImportItemRequest("https://youtu.be/abc", null),
            Importer(db, _ => TestHelpers.Ok("""{"items":[]}""")));

        Assert.IsInstanceOfType<NotFoundResult>(result.Result);
    }

    [TestMethod]
    public async Task ImportFromUrl_Returns502_WhenYouTubeFails()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();

        var result = await Create(db).ImportFromUrl(
            new RSSItemsController.ImportItemRequest("https://youtu.be/abc", null),
            Importer(db, _ => new HttpResponseMessage(HttpStatusCode.Forbidden)));

        Assert.AreEqual(502, ((ObjectResult)result.Result!).StatusCode);
    }
}