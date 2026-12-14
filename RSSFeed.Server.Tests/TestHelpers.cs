using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Data;
using RSSFeed.Server.Models;
using System.Net;
using System.Security.Claims;

namespace RSSFeed.Server.Tests
{
    sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = new();
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests.Add(request);
            return Task.FromResult(respond(request));
        }
    }

    static class TestHelpers
    {
        public const string UserA = "user-a";
        public const string UserB = "user-b";

        public static async Task<AppDbContext> CreateDbContextAsync()
        {
            var conn = new SqliteConnection("DataSource=:memory:");
            await conn.OpenAsync();
            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
            var db = new AppDbContext(options);
            await db.Database.EnsureCreatedAsync();
            db.Users.AddRange(NewUser(UserA), NewUser(UserB));
            await db.SaveChangesAsync();
            return db;
        }

        static ApplicationUser NewUser(string id) => new()
        {
            Id = id,
            UserName = id,
            NormalizedUserName = id.ToUpperInvariant(),
            Email = $"{id}@test.com"
        };

        public static T AsUser<T>(this T controller, string userId) where T : ControllerBase
        {
            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext
                {
                    User = new ClaimsPrincipal(new ClaimsIdentity(
                        [new Claim(ClaimTypes.NameIdentifier, userId)], "test"))
                }
            };
            return controller;
        }

        public static HttpResponseMessage Ok(string body, string mediaType = "text/plain") =>
            new(HttpStatusCode.OK) { Content = new StringContent(body, System.Text.Encoding.UTF8, mediaType) };

        public static async Task<Tag> AddTagAsync(AppDbContext db, string name, string userId = UserA)
        {
            var tag = new Tag { Name = name, UserId = userId };
            db.Tags.Add(tag); await db.SaveChangesAsync();
            return tag;
        }

        // Subscribes `subscriber` to the new feed; pass null for a feed nobody follows.
        public static async Task<Feed> AddFeedAsync(AppDbContext db, string link = "https://example.com/feed.xml", string? subscriber = UserA)
        {
            var feed = new Feed { Link = link };
            db.Feeds.Add(feed); await db.SaveChangesAsync();
            if (subscriber is not null) await SubscribeAsync(db, feed.Id, subscriber);
            return feed;
        }

        public static async Task SubscribeAsync(AppDbContext db, int feedId, string userId)
        {
            db.UserFeeds.Add(new UserFeed { FeedId = feedId, UserId = userId });
            await db.SaveChangesAsync();
        }

        // Solo items (feedId == null) belong to UserA unless userId is given.
        public static async Task<RSSItem> AddItemAsync(AppDbContext db, string guid, int? feedId = null,
            string? userId = null, DateTime? pubDate = null)
        {
            var item = new RSSItem
            {
                FeedGuid = guid,
                Title = guid,
                Link = $"https://e.com/{guid}",
                FeedId = feedId,
                UserId = userId ?? (feedId is null ? UserA : null),
                PubDate = pubDate ?? default
            };
            db.RSSItems.Add(item);
            await db.SaveChangesAsync();
            return item;
        }

        public static async Task<RSSItemTag> AddItemTagAsync(AppDbContext db, int itemId, Guid tagId)
        {
            var link = new RSSItemTag { RSSItemId = itemId, TagId = tagId };
            db.RSSItemTags.Add(link);
            await db.SaveChangesAsync();
            return link;
        }
    }
}
