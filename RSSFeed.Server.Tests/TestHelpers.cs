using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Data;
using RSSFeed.Server.Models;
using System.Net;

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
        public static async Task<AppDbContext> CreateDbContextAsync()
        {
            var conn = new SqliteConnection("DataSource=:memory:");
            await conn.OpenAsync();
            var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlite(conn).Options;
            var db = new AppDbContext(options);
            await db.Database.EnsureCreatedAsync();
            return db;
        }
        public static HttpResponseMessage Ok(string body, string mediaType = "text/plain") =>
        new(HttpStatusCode.OK) { Content = new StringContent(body, System.Text.Encoding.UTF8, mediaType) };

        public static async Task<RSSItem> AddItemAsync(AppDbContext db, string guid, int? feedId = null)
        {
            var item = new RSSItem { FeedGuid = guid, Title = guid, Link = $"https://e.com/{guid}", FeedId = feedId };
            db.RSSItems.Add(item);
            await db.SaveChangesAsync();
            return item;
        }

        public static async Task<RSSItemTag> AddItemTagAsync(AppDbContext db, int itemId, int tagId)
        {
            var link = new RSSItemTag { RSSItemId = itemId, TagId = tagId };
            db.RSSItemTags.Add(link);
            await db.SaveChangesAsync();
            return link;
        }
    }
}
