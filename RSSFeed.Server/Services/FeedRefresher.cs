using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Xml.Linq;
using RSSFeed.Server.Data;
using RSSFeed.Server.Models;

namespace RSSFeed.Server.Services
{
    public class FeedRefresher(HttpClient client, AppDbContext db) : IFeedRefresher
    {
        public async Task RefreshAsync(Feed feed, CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, feed.Link);
            request.Headers.UserAgent.ParseAdd("RSSFeed.Server");

            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            XDocument doc = await XDocument.LoadAsync(stream, LoadOptions.None, cancellationToken);

            var items = doc.Descendants("item")
                .Select(item => new RSSItem
                {
                    Title = item.Element("title")?.Value ?? string.Empty,
                    Link = item.Element("link")?.Value ?? string.Empty,
                    Description = item.Element("description")?.Value,
                    PubDate = DateTime.TryParse(item.Element("pubDate")?.Value, out var pubDate) ? pubDate : DateTime.MinValue,
                    FeedGuid = item.Element("guid")?.Value ?? item.Element("link")?.Value ?? string.Empty
                })
                .ToList();

            foreach (var item in items)
            {
                // Here you would typically save the item to your database
                // For example:
                // await _dbContext.RSSItems.AddAsync(item, cancellationToken);
                // For testing, just WriteLine the information

                Console.WriteLine($"<----- Title: {item.Title}, Link: {item.Link}, PubDate: {item.PubDate}");
            }

        }

        public Task RefreshAllAsync(CancellationToken cancellationToken)
        {
            Console.WriteLine("Refreshing all feeds...");
            return Task.CompletedTask;
        }

    }
}
