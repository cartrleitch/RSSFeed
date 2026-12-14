using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Data;
using RSSFeed.Server.Models;
using RSSFeed.Server.Services;
using static RSSFeed.Server.Tests.TestHelpers;

namespace RSSFeed.Server.Tests
{
    sealed class FakeRefresher(Func<Feed, Task>? onRefresh = null) : IFeedRefresher
    {
        public int Calls { get; private set; }
        public Task RefreshAsync(Feed feed, CancellationToken ct)
        {
            Calls++;
            return onRefresh?.Invoke(feed) ?? Task.CompletedTask;
        }
        public Task RefreshAllAsync(CancellationToken ct) => Task.CompletedTask;
    }

    [TestClass]
    public class FeedsControllerTests
    {
        static FeedsController Make(AppDbContext db, IFeedRefresher r, string userId = UserA) =>
            new FeedsController(db, r).AsUser(userId);

        [TestMethod]
        [DataRow("not a url")]
        [DataRow("ftp://example.com/feed")]
        [DataRow("")]
        public async Task PostFeed_InvalidUrl_ReturnsBadRequest(string link)
        {
            await using var db = await CreateDbContextAsync();
            var result = await Make(db, new FakeRefresher()).PostFeed(new(link));
            Assert.IsInstanceOfType<BadRequestObjectResult>(result.Result);
            Assert.AreEqual(0, await db.Feeds.CountAsync());
        }

        [TestMethod]
        public async Task PostFeed_Success_PersistsFeed_AndSubscribesCaller()
        {
            await using var db = await CreateDbContextAsync();
            var result = await Make(db, new FakeRefresher()).PostFeed(new("https://example.com/feed.xml"));
            Assert.IsInstanceOfType<CreatedAtActionResult>(result.Result);
            Assert.AreEqual(1, await db.Feeds.CountAsync());
            Assert.AreEqual(UserA, (await db.UserFeeds.SingleAsync()).UserId);
        }

        [TestMethod]
        public async Task PostFeed_ExistingFeed_SubscribesWithoutRefreshingOrDuplicating()
        {
            await using var db = await CreateDbContextAsync();
            var feed = await AddFeedAsync(db, "https://example.com/feed.xml", UserB);
            var refresher = new FakeRefresher();

            var result = await Make(db, refresher).PostFeed(new("https://example.com/feed.xml"));

            Assert.IsInstanceOfType<CreatedAtActionResult>(result.Result);
            Assert.AreEqual(0, refresher.Calls);
            Assert.AreEqual(1, await db.Feeds.CountAsync());
            Assert.AreEqual(2, await db.UserFeeds.CountAsync(uf => uf.FeedId == feed.Id));
        }

        [TestMethod]
        public async Task PostFeed_AlreadySubscribed_DoesNotDuplicateSubscription()
        {
            await using var db = await CreateDbContextAsync();
            await AddFeedAsync(db, "https://example.com/feed.xml");

            await Make(db, new FakeRefresher()).PostFeed(new("https://example.com/feed.xml"));

            Assert.AreEqual(1, await db.UserFeeds.CountAsync());
        }

        [TestMethod]
        public async Task PostFeed_RefreshFails_RollsBackFeed()
        {
            await using var db = await CreateDbContextAsync();
            var sut = Make(db, new FakeRefresher(_ => throw new HttpRequestException("boom")));
            var result = await sut.PostFeed(new("https://example.com/feed.xml"));
            Assert.IsInstanceOfType<BadRequestObjectResult>(result.Result);
            Assert.AreEqual(0, await db.Feeds.CountAsync());
            Assert.AreEqual(0, await db.UserFeeds.CountAsync());
        }

        [TestMethod]
        public async Task PostFeed_RefreshResolvesToExistingFeed_SubscribesToExistingAndDropsNew()
        {
            await using var db = await CreateDbContextAsync();
            var existing = await AddFeedAsync(db, "https://www.youtube.com/channel/UC1", UserB);
            var refresher = new FakeRefresher(f => { f.Link = existing.Link; return Task.CompletedTask; });

            var result = await Make(db, refresher).PostFeed(new("https://www.youtube.com/@handle"));

            var feed = (Feed)((CreatedAtActionResult)result.Result!).Value!;
            Assert.AreEqual(existing.Id, feed.Id);
            Assert.AreEqual(1, await db.Feeds.CountAsync());
            Assert.IsTrue(await db.UserFeeds.AnyAsync(uf => uf.FeedId == existing.Id && uf.UserId == UserA));
        }

        [TestMethod]
        public async Task GetFeeds_ReturnsOnlySubscribedFeeds()
        {
            await using var db = await CreateDbContextAsync();
            await AddFeedAsync(db, "https://e.com/mine");
            await AddFeedAsync(db, "https://e.com/theirs", UserB);

            var feeds = (await Make(db, new FakeRefresher()).GetFeed()).Value!.ToList();

            Assert.AreEqual("https://e.com/mine", feeds.Single().Link);
        }

        [TestMethod]
        public async Task GetFeed_Unsubscribed_ReturnsNotFound()
        {
            await using var db = await CreateDbContextAsync();
            var theirs = await AddFeedAsync(db, subscriber: UserB);
            var sut = Make(db, new FakeRefresher());

            Assert.IsInstanceOfType<NotFoundResult>((await sut.GetFeed(theirs.Id)).Result);
            Assert.IsInstanceOfType<NotFoundResult>((await sut.GetFeed(42)).Result);
        }

        [TestMethod]
        public async Task GetRSSItemsByFeedId_OrdersByPubDateDescending_Or404WhenEmpty()
        {
            await using var db = await CreateDbContextAsync();
            var feed = await AddFeedAsync(db, "https://e.com");
            var sut = Make(db, new FakeRefresher());
            Assert.IsInstanceOfType<NotFoundResult>((await sut.GetRSSItemsByFeedId(feed.Id)).Result);

            await AddItemAsync(db, "old", feed.Id, pubDate: new DateTime(2026, 1, 1));
            await AddItemAsync(db, "new", feed.Id, pubDate: new DateTime(2026, 2, 1));

            var items = (await sut.GetRSSItemsByFeedId(feed.Id)).Value!.ToList();
            CollectionAssert.AreEqual(new[] { "new", "old" }, items.Select(i => i.Title).ToList());
        }

        [TestMethod]
        public async Task GetRSSItemsByFeedId_Unsubscribed_ReturnsNotFound()
        {
            await using var db = await CreateDbContextAsync();
            var theirs = await AddFeedAsync(db, subscriber: UserB);
            await AddItemAsync(db, "a", theirs.Id);

            var result = await Make(db, new FakeRefresher()).GetRSSItemsByFeedId(theirs.Id);

            Assert.IsInstanceOfType<NotFoundResult>(result.Result);
        }

        [TestMethod]
        public async Task DeleteFeed_LastSubscriber_RemovesFeedAndItems()
        {
            await using var db = await CreateDbContextAsync();
            var feed = await AddFeedAsync(db, "https://e.com");
            await AddItemAsync(db, "g", feed.Id);

            var result = await Make(db, new FakeRefresher()).DeleteFeed(feed.Id);

            Assert.IsInstanceOfType<NoContentResult>(result);
            Assert.AreEqual(0, await db.RSSItems.CountAsync());
            Assert.AreEqual(0, await db.Feeds.CountAsync());
        }

        [TestMethod]
        public async Task DeleteFeed_OtherSubscribersRemain_OnlyUnsubscribesCaller()
        {
            await using var db = await CreateDbContextAsync();
            var feed = await AddFeedAsync(db, "https://e.com");
            await SubscribeAsync(db, feed.Id, UserB);
            var item = await AddItemAsync(db, "g", feed.Id);
            var myTag = await AddTagAsync(db, "Saved");
            var theirTag = await AddTagAsync(db, "Saved", UserB);
            await AddItemTagAsync(db, item.Id, myTag.Id);
            await AddItemTagAsync(db, item.Id, theirTag.Id);

            await Make(db, new FakeRefresher()).DeleteFeed(feed.Id);

            Assert.AreEqual(1, await db.Feeds.CountAsync());
            Assert.AreEqual(1, await db.RSSItems.CountAsync());
            Assert.AreEqual(UserB, (await db.UserFeeds.SingleAsync()).UserId);
            Assert.AreEqual(theirTag.Id, (await db.RSSItemTags.SingleAsync()).TagId);
        }

        [TestMethod]
        public async Task DeleteFeed_NotSubscribed_ReturnsNotFound_AndKeepsFeed()
        {
            await using var db = await CreateDbContextAsync();
            var theirs = await AddFeedAsync(db, subscriber: UserB);

            var result = await Make(db, new FakeRefresher()).DeleteFeed(theirs.Id);

            Assert.IsInstanceOfType<NotFoundResult>(result);
            Assert.AreEqual(1, await db.Feeds.CountAsync());
        }

        [TestMethod]
        public async Task RefreshFeed_Unsubscribed_ReturnsNotFound()
        {
            await using var db = await CreateDbContextAsync();
            var theirs = await AddFeedAsync(db, subscriber: UserB);
            var refresher = new FakeRefresher();

            var result = await Make(db, refresher).RefreshFeed(theirs.Id);

            Assert.IsInstanceOfType<NotFoundResult>(result.Result);
            Assert.AreEqual(0, refresher.Calls);
        }

        [TestMethod]
        public async Task RefreshFeed_RecentlyFetched_ReturnsBadRequest()
        {
            await using var db = await CreateDbContextAsync();
            var feed = await AddFeedAsync(db);
            feed.LastFetched = DateTime.UtcNow;
            await db.SaveChangesAsync();
            var refresher = new FakeRefresher();

            var result = await Make(db, refresher).RefreshFeed(feed.Id);

            Assert.IsInstanceOfType<BadRequestObjectResult>(result.Result);
            Assert.AreEqual(0, refresher.Calls);
        }

        [TestMethod]
        public async Task RefreshFeed_Stale_RefreshesAndReturnsOk()
        {
            await using var db = await CreateDbContextAsync();
            var feed = await AddFeedAsync(db);
            var refresher = new FakeRefresher();

            var result = await Make(db, refresher).RefreshFeed(feed.Id);

            Assert.IsInstanceOfType<OkObjectResult>(result.Result);
            Assert.AreEqual(1, refresher.Calls);
        }

        [TestMethod]
        public async Task RefreshFeed_HttpFailure_ReturnsBadRequest()
        {
            await using var db = await CreateDbContextAsync();
            var feed = await AddFeedAsync(db);
            var sut = Make(db, new FakeRefresher(_ => throw new HttpRequestException("boom")));

            Assert.IsInstanceOfType<BadRequestObjectResult>((await sut.RefreshFeed(feed.Id)).Result);
        }
    }
}