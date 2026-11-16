using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using RSSFeed.Server.Data;
using RSSFeed.Server.Models;
using RSSFeed.Server.Services;
using System.Net;
using Microsoft.Data.Sqlite;

sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        => Task.FromResult(respond(request));
}

[TestClass]
public class FeedRefresherTests
{
    const string Rss = """
        <rss version="2.0"><channel><title>Test</title>
          <item><title>One</title><link>https://e.com/1</link><guid>g1</guid>
                <pubDate>Tue, 10 Nov 2026 10:00:00 GMT</pubDate></item>
        </channel></rss>
        """;

    [TestMethod]
    public async Task RefreshAsync_SavesItemsOnlyOnce()
    {
        using var conn = new SqliteConnection("DataSource=:memory:");
        conn.Open();
        var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
        using var db = new AppDbContext(options);
        db.Database.EnsureCreated();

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
}