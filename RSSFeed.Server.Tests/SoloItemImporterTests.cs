using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RSSFeed.Server.Models;
using RSSFeed.Server.Services;
using System.Net;

namespace RSSFeed.Server.Tests;

[TestClass]
public class SoloItemImporterTests
{
    const string VideoJson = """
    {"items":[{"id":"abc","snippet":{"title":"T","description":"D","channelTitle":"Chan",
      "publishedAt":"2026-01-02T03:04:05Z","thumbnails":{"high":{"url":"h"}}},
      "contentDetails":{"duration":"PT1H2M3S"}}]}
    """;
    const string Url = "https://www.youtube.com/watch?v=abc";
    const string UserId = TestHelpers.UserA;

    internal static SoloItemImporter Create(Data.AppDbContext db, StubHandler h) =>
        new(db, new YouTubeClient(
            new HttpClient(h) { BaseAddress = new Uri("https://www.googleapis.com/youtube/v3/") },
            Options.Create(new YouTubeOptions { ApiKey = "k" })));

    [TestMethod]
    public async Task ImportAsync_CreatesStandaloneItem_WithMappedFields()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var sut = Create(db, new StubHandler(_ => TestHelpers.Ok(VideoJson)));

        var item = await sut.ImportAsync(Url, null, UserId, CancellationToken.None);

        Assert.IsNotNull(item);
        var saved = await db.RSSItems.SingleAsync();
        Assert.IsNull(saved.FeedId);
        Assert.AreEqual("yt:video:abc", saved.FeedGuid);
        Assert.AreEqual("T", saved.Title);
        Assert.AreEqual("https://www.youtube.com/watch?v=abc", saved.Link);
        Assert.AreEqual("Chan", saved.Author);
        Assert.AreEqual("h", saved.ThumbnailUrl);
        Assert.AreEqual(3723, saved.DurationSeconds);
    }

    [TestMethod]
    [DataRow("https://vimeo.com/1")]
    [DataRow("garbage")]
    public async Task ImportAsync_ThrowsArgumentException_ForInvalidUrl(string url)
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var handler = new StubHandler(_ => TestHelpers.Ok(VideoJson));

        await Assert.ThrowsExactlyAsync<ArgumentException>(
            () => Create(db, handler).ImportAsync(url, null, UserId, CancellationToken.None));
        Assert.AreEqual(0, handler.Requests.Count);
    }

    [TestMethod]
    public async Task ImportAsync_IsIdempotent_AndSkipsSecondApiCall()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var handler = new StubHandler(_ => TestHelpers.Ok(VideoJson));
        var sut = Create(db, handler);

        var first = await sut.ImportAsync(Url, null, UserId, CancellationToken.None);
        var second = await sut.ImportAsync("https://youtu.be/abc?si=x", null, UserId, CancellationToken.None);

        Assert.AreEqual(first!.Id, second!.Id);
        Assert.AreEqual(1, await db.RSSItems.CountAsync());
        Assert.AreEqual(1, handler.Requests.Count);
    }

    [TestMethod]
    public async Task ImportAsync_LinksTag_Once()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var sut = Create(db, new StubHandler(_ => TestHelpers.Ok(VideoJson)));
        var tag = await TestHelpers.AddTagAsync(db, "Saved");

        var item = await sut.ImportAsync(Url, 1, UserId, CancellationToken.None);
        await sut.ImportAsync(Url, tag.Id, UserId, CancellationToken.None);

        var link = await db.RSSItemTags.SingleAsync();
        Assert.AreEqual(item!.Id, link.RSSItemId);
        Assert.AreEqual(tag.Id, link.TagId);
    }

    [TestMethod]
    public async Task ImportAsync_ExistingItem_GetsTaggedWithoutRefetch()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var handler = new StubHandler(_ => TestHelpers.Ok(VideoJson));
        var sut = Create(db, handler);
        var tag = await TestHelpers.AddTagAsync(db, "Saved");

        await sut.ImportAsync(Url, null, UserId, CancellationToken.None);

        await sut.ImportAsync(Url, tag.Id, UserId, CancellationToken.None);

        Assert.AreEqual(1, handler.Requests.Count);
        Assert.AreEqual(tag.Id, await db.RSSItemTags.CountAsync());
    }

    [TestMethod]
    public async Task ImportAsync_ReturnsNull_AndSavesNothing_WhenVideoNotFound()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var sut = Create(db, new StubHandler(_ => TestHelpers.Ok("""{"items":[]}""")));
        var tag = await TestHelpers.AddTagAsync(db, "Saved");

        Assert.IsNull(await sut.ImportAsync(Url, tag.Id, UserId, CancellationToken.None));
        Assert.AreEqual(0, await db.RSSItems.CountAsync());
        Assert.AreEqual(0, await db.RSSItemTags.CountAsync());
    }

    [TestMethod]
    public async Task ImportAsync_PropagatesHttpErrors_AndSavesNothing()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var sut = Create(db, new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.Forbidden)));

        await Assert.ThrowsExactlyAsync<HttpRequestException>(
            () => sut.ImportAsync(Url, null, UserId, CancellationToken.None));
        Assert.AreEqual(0, await db.RSSItems.CountAsync());
    }

    [TestMethod]
    public async Task ImportAsync_DoesNotMatchFeedItemsWithSameGuid()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var feed = new Feed { Link = "https://www.youtube.com/channel/UC1" };
        db.Feeds.Add(feed);
        await db.SaveChangesAsync();
        db.RSSItems.Add(new RSSItem { FeedId = feed.Id, FeedGuid = "yt:video:abc", Title = "feed copy", Link = "l" });
        await db.SaveChangesAsync();
        var sut = Create(db, new StubHandler(_ => TestHelpers.Ok(VideoJson)));

        var item = await sut.ImportAsync(Url, null, UserId, CancellationToken.None);

        Assert.IsNull(item!.FeedId);
        Assert.AreEqual(2, await db.RSSItems.CountAsync());
    }

    [TestMethod]
    public async Task ImportAsync_SameVideoForTwoUsers_CreatesSeparateItems()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var sut = Create(db, new StubHandler(_ => TestHelpers.Ok(VideoJson)));

        var a = await sut.ImportAsync(Url, null, TestHelpers.UserA, CancellationToken.None);
        var b = await sut.ImportAsync(Url, null, TestHelpers.UserB, CancellationToken.None);

        Assert.AreNotEqual(a!.Id, b!.Id);
        Assert.AreEqual(TestHelpers.UserB, b.UserId);
        Assert.AreEqual(2, await db.RSSItems.CountAsync());
    }

    [TestMethod]
    public async Task ImportAsync_TagOwnedByAnotherUser_Throws_AndSavesNothing()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var theirs = await TestHelpers.AddTagAsync(db, "Theirs", TestHelpers.UserB);
        var sut = Create(db, new StubHandler(_ => TestHelpers.Ok(VideoJson)));

        await Assert.ThrowsExactlyAsync<ArgumentException>(
            () => sut.ImportAsync(Url, theirs.Id, UserId, CancellationToken.None));
        Assert.AreEqual(0, await db.RSSItems.CountAsync());
        Assert.AreEqual(0, await db.RSSItemTags.CountAsync());
    }
}