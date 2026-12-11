using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using RSSFeed.Server.Data;
using RSSFeed.Server.Models;
using RSSFeed.Server.Services;
using Microsoft.EntityFrameworkCore;

namespace RSSFeed.Server.Tests
{
    sealed class FakeRefresher(Func<Feed, Task>? onRefresh = null) : IFeedRefresher
    {
        public Task RefreshAsync(Feed feed, CancellationToken ct) => onRefresh?.Invoke(feed) ?? Task.CompletedTask;
        public Task RefreshAllAsync(CancellationToken ct) => Task.CompletedTask;
    }
    [TestClass]
    public class FeedsControllerTests
    {
        static FeedsController Make(AppDbContext db, IFeedRefresher r) => new(db, r)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };

        [TestMethod]
        [DataRow("not a url")]
        [DataRow("ftp://example.com/feed")]
        [DataRow("")]
        public async Task PostFeed_InvalidUrl_ReturnsBadRequest(string link)
        {
            await using var db = await TestHelpers.CreateDbContextAsync();
            var result = await Make(db, new FakeRefresher()).PostFeed(new(link));
            Assert.IsInstanceOfType<BadRequestObjectResult>(result.Result);
            Assert.AreEqual(0, await db.Feeds.CountAsync());
        }

        [TestMethod]
        public async Task PostFeed_Success_PersistsFeedAndReturnsCreated()
        {
            await using var db = await TestHelpers.CreateDbContextAsync();
            var result = await Make(db, new FakeRefresher()).PostFeed(new("https://example.com/feed.xml"));
            Assert.IsInstanceOfType<CreatedAtActionResult>(result.Result);
            Assert.AreEqual(1, await db.Feeds.CountAsync());
        }

        [TestMethod]
        public async Task PostFeed_RefreshFails_RollsBackFeed()
        {
            await using var db = await TestHelpers.CreateDbContextAsync();
            var sut = Make(db, new FakeRefresher(_ => throw new HttpRequestException("boom")));
            var result = await sut.PostFeed(new("https://example.com/feed.xml"));
            Assert.IsInstanceOfType<BadRequestObjectResult>(result.Result);
            Assert.AreEqual(0, await db.Feeds.CountAsync());
        }

        [TestMethod]
        public async Task GetRSSItemsByFeedId_OrdersByPubDateDescending_Or404WhenEmpty()
        {
            await using var db = await TestHelpers.CreateDbContextAsync();
            var feed = new Feed { Link = "https://e.com" };
            db.Feeds.Add(feed); await db.SaveChangesAsync();
            var sut = Make(db, new FakeRefresher());
            Assert.IsInstanceOfType<NotFoundResult>((await sut.GetRSSItemsByFeedId(feed.Id)).Result);

            db.RSSItems.AddRange(
                new RSSItem { FeedId = feed.Id, Title = "old", Link = "l1", FeedGuid = "1", PubDate = new DateTime(2026, 1, 1) },
                new RSSItem { FeedId = feed.Id, Title = "new", Link = "l2", FeedGuid = "2", PubDate = new DateTime(2026, 2, 1) });
            await db.SaveChangesAsync();

            var items = (await sut.GetRSSItemsByFeedId(feed.Id)).Value!.ToList();
            CollectionAssert.AreEqual(new[] { "new", "old" }, items.Select(i => i.Title).ToList());
        }

        [TestMethod]
        public async Task DeleteFeed_RemovesFeedAndItems()
        {
            await using var db = await TestHelpers.CreateDbContextAsync();
            var feed = new Feed { Link = "https://e.com" };
            db.Feeds.Add(feed); await db.SaveChangesAsync();
            db.RSSItems.Add(new RSSItem { FeedId = feed.Id, Title = "t", Link = "l", FeedGuid = "g" });
            await db.SaveChangesAsync();

            var result = await Make(db, new FakeRefresher()).DeleteFeed(feed.Id);

            Assert.IsInstanceOfType<NoContentResult>(result);
            Assert.AreEqual(0, await db.RSSItems.CountAsync());
            Assert.AreEqual(0, await db.Feeds.CountAsync());
        }

        [TestMethod]
        public async Task GetFeed_Missing_ReturnsNotFound_AndPutIdMismatch_ReturnsBadRequest()
        {
            await using var db = await TestHelpers.CreateDbContextAsync();
            var sut = Make(db, new FakeRefresher());
            Assert.IsInstanceOfType<NotFoundResult>((await sut.GetFeed(42)).Result);
            Assert.IsInstanceOfType<BadRequestResult>(await sut.PutFeed(1, new Feed { Id = 2, Link = "x" }));
        }
    }
}
