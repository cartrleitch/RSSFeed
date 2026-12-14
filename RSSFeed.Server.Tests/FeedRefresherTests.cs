using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RSSFeed.Server.Data;
using RSSFeed.Server.Models;
using RSSFeed.Server.Services;
using System.Net;
using Microsoft.Data.Sqlite;
using RSSFeed.Server.Tests;

[TestClass]
public class FeedRefresherTests
{
    const string Rss = """
        <rss version="2.0"><channel><title>Test</title>
          <item><title>One</title><link>https://e.com/1</link><guid>g1</guid>
                <pubDate>Tue, 10 Nov 2026 10:00:00 GMT</pubDate></item>
        </channel></rss>
        """;
    static FeedRefresher MakeSut(AppDbContext db, Func<HttpRequestMessage, HttpResponseMessage> respond)
    {
        var http = new HttpClient(new StubHandler(respond)) { BaseAddress = new Uri("https://www.googleapis.com/youtube/v3/") };
        return new FeedRefresher(http, db, new YouTubeClient(http, Options.Create(new YouTubeOptions { ApiKey = "k" })));
    }

    [TestMethod]
    public async Task RefreshAsync_SavesItemsOnlyOnce()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();

        var feed = new Feed { Link = "https://example.com/feed.xml" };
        db.Feeds.Add(feed);
        await db.SaveChangesAsync();

        using var http = new HttpClient(new StubHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent(Rss) }));
        var sut = new FeedRefresher(http, db, new YouTubeClient(http, Options.Create(new YouTubeOptions())));

        await sut.RefreshAsync(feed, CancellationToken.None);
        await sut.RefreshAsync(feed, CancellationToken.None);

        Assert.AreEqual(1, await db.RSSItems.CountAsync());
        Assert.AreEqual(feed.Id, (await db.RSSItems.SingleAsync()).FeedId);
    }
    [TestMethod]
    public async Task RefreshAsync_PopulatesFeedMetadata()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var feed = new Feed { Link = "https://example.com/feed.xml" };
        db.Feeds.Add(feed); await db.SaveChangesAsync();

        await MakeSut(db, _ => TestHelpers.Ok(Rss)).RefreshAsync(feed, CancellationToken.None);

        Assert.AreEqual("Test", feed.Title);
    }

    [TestMethod]
    public async Task RefreshAsync_DedupesGuidsWithinPayload_AndFallsBackToLinkWhenNoGuid()
    {
        const string xml = """
        <rss version="2.0"><channel><title>T</title>
          <item><title>A</title><link>https://e.com/a</link><guid>dup</guid></item>
          <item><title>A2</title><link>https://e.com/a2</link><guid>dup</guid></item>
          <item><title>B</title><link>https://e.com/b</link></item>
        </channel></rss>
        """;
        await using var db = await TestHelpers.CreateDbContextAsync();
        var feed = new Feed { Link = "https://example.com/feed.xml" };
        db.Feeds.Add(feed); await db.SaveChangesAsync();

        await MakeSut(db, _ => TestHelpers.Ok(xml)).RefreshAsync(feed, CancellationToken.None);

        var guids = await db.RSSItems.Select(i => i.FeedGuid).ToListAsync();
        CollectionAssert.AreEquivalent(new[] { "dup", "https://e.com/b" }, guids);
    }

    [TestMethod]
    public async Task RefreshAsync_ExtractsMediaThumbnail()
    {
        const string xml = """
        <rss version="2.0" xmlns:media="http://search.yahoo.com/mrss/"><channel><title>T</title>
          <item><title>A</title><link>https://e.com/a</link><guid>a</guid>
            <media:thumbnail url="https://img/a.jpg"/></item>
        </channel></rss>
        """;
        await using var db = await TestHelpers.CreateDbContextAsync();
        var feed = new Feed { Link = "https://example.com/feed.xml" };
        db.Feeds.Add(feed); await db.SaveChangesAsync();

        await MakeSut(db, _ => TestHelpers.Ok(xml)).RefreshAsync(feed, CancellationToken.None);

        Assert.AreEqual("https://img/a.jpg", (await db.RSSItems.SingleAsync()).ThumbnailUrl);
    }

    [TestMethod]
    public async Task RefreshAsync_Throws_OnHttpErrorAndMalformedXml()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var feed = new Feed { Link = "https://example.com/feed.xml" };
        db.Feeds.Add(feed); await db.SaveChangesAsync();

        await Assert.ThrowsExactlyAsync<HttpRequestException>(() =>
            MakeSut(db, _ => new HttpResponseMessage(HttpStatusCode.NotFound)).RefreshAsync(feed, CancellationToken.None));
        await Assert.ThrowsExactlyAsync<System.Xml.XmlException>(() =>
            MakeSut(db, _ => TestHelpers.Ok("not xml")).RefreshAsync(feed, CancellationToken.None));
    }

    [TestMethod]
    public async Task RefreshAsync_YouTube_KnownChannel_UsesDerivedUploadsPlaylist()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var feed = new Feed { Link = "https://www.youtube.com/channel/UCabc", Title = "Existing", Author = "Me" };
        db.Feeds.Add(feed); await db.SaveChangesAsync();
        string? requested = null;

        await MakeSut(db, req =>
        {
            requested ??= req.RequestUri!.ToString();
            return TestHelpers.Ok("""
            {"items":[{"snippet":{"title":"V","publishedAt":"2026-01-01T00:00:00Z",
              "thumbnails":{"high":{"url":"t"}}},"contentDetails":{"videoId":"vid1"}}]}
            """);
        }).RefreshAsync(feed, CancellationToken.None);

        StringAssert.Contains(requested!, "playlistId=UUabc");
        Assert.AreEqual("yt:video:vid1", (await db.RSSItems.SingleAsync()).FeedGuid);
    }

    [TestMethod]
    public async Task RefreshAsync_YouTube_ChannelNotFound_Throws()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var feed = new Feed { Link = "https://www.youtube.com/@nobody" };
        db.Feeds.Add(feed); await db.SaveChangesAsync();

        await Assert.ThrowsExactlyAsync<HttpRequestException>(() =>
            MakeSut(db, _ => TestHelpers.Ok("""{"items":[]}""")).RefreshAsync(feed, CancellationToken.None));
    }

    [TestMethod]
    public async Task RefreshAsync_YouTube_StoresDurationSeconds()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var feed = new Feed { Link = "https://www.youtube.com/channel/UCabc", Title = "Existing", Author = "Me" };
        db.Feeds.Add(feed); await db.SaveChangesAsync();

        await MakeSut(db, req => req.RequestUri!.AbsolutePath.EndsWith("/playlistItems")
            ? TestHelpers.Ok("""
          {"items":[{"snippet":{"title":"V","publishedAt":"2026-01-01T00:00:00Z",
            "thumbnails":{"high":{"url":"t"}}},"contentDetails":{"videoId":"vid1"}}]}
          """)
            : TestHelpers.Ok("""{"items":[{"id":"vid1","contentDetails":{"duration":"PT2M5S"}}]}"""))
            .RefreshAsync(feed, CancellationToken.None);

        Assert.AreEqual(125, (await db.RSSItems.SingleAsync()).DurationSeconds);
    }

    [TestMethod]
    public async Task RefreshAsync_LeavesSoloItemsAlone_EvenWithSameGuid()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var solo = await TestHelpers.AddItemAsync(db, "g1");
        var tag = await TestHelpers.AddTagAsync(db, "Saved");
        await TestHelpers.AddItemTagAsync(db, solo.Id, tag.Id);
        var feed = new Feed { Link = "https://example.com/feed.xml" };
        db.Feeds.Add(feed); await db.SaveChangesAsync();

        await MakeSut(db, _ => TestHelpers.Ok(Rss)).RefreshAsync(feed, CancellationToken.None);

        Assert.AreEqual(2, await db.RSSItems.CountAsync());
        var keptSolo = await db.RSSItems.SingleAsync(i => i.Id == solo.Id);
        Assert.IsNull(keptSolo.FeedId);
        Assert.AreEqual(TestHelpers.UserA, keptSolo.UserId);
        Assert.AreEqual(1, await db.RSSItemTags.CountAsync(t => t.RSSItemId == solo.Id));
    }

    [TestMethod]
    public async Task RefreshAsync_DoesNotAdoptSoloItems_WithDifferentGuid()
    {
        await using var db = await TestHelpers.CreateDbContextAsync();
        var solo = await TestHelpers.AddItemAsync(db, "other");
        var feed = new Feed { Link = "https://example.com/feed.xml" };
        db.Feeds.Add(feed); await db.SaveChangesAsync();

        await MakeSut(db, _ => TestHelpers.Ok(Rss)).RefreshAsync(feed, CancellationToken.None);

        Assert.AreEqual(2, await db.RSSItems.CountAsync());
        Assert.IsNull((await db.RSSItems.SingleAsync(i => i.Id == solo.Id)).FeedId);
    }
}