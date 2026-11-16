using System.ServiceModel.Syndication;
using System.Xml;
using RSSFeed.Server.Data;
using RSSFeed.Server.Models;
using Microsoft.EntityFrameworkCore;
using System.Xml.Linq;

namespace RSSFeed.Server.Services
{
    public class FeedRefresher(HttpClient client, AppDbContext db) : IFeedRefresher
    {
        public async Task RefreshAsync(Feed feed, CancellationToken cancellationToken)
        {
            using var request = new HttpRequestMessage(HttpMethod.Get, feed.Link);
            request.Headers.UserAgent.ParseAdd("Mozilla/5.0 (compatible; RSSFeed/1.0)");

            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var reader = XmlReader.Create(stream, new XmlReaderSettings { Async = true });
            var syndicationFeed = SyndicationFeed.Load(reader);

            var existingGuids = await db.RSSItems
                .Where(item => item.FeedId == feed.Id)
                .Select(item => item.FeedGuid)
                .ToHashSetAsync(cancellationToken);

            var items = syndicationFeed.Items
                .Select(item => new RSSItem
                {
                    FeedId = feed.Id,
                    Title = item.Title.Text,
                    Link = item.Links.FirstOrDefault()?.Uri.ToString() ?? string.Empty,
                    Description = GetDescription(item),
                    PubDate = item.PublishDate.UtcDateTime,
                    Feed = feed,
                    FeedGuid = item.Id ?? item.Links.FirstOrDefault()?.Uri.ToString() ?? string.Empty
                }).Where(i => !existingGuids.Contains(i.FeedGuid))
                .DistinctBy(i => i.FeedGuid)
                .ToList();

            foreach (var item in items)
            {
                await db.RSSItems.AddAsync(item, cancellationToken);
                Console.WriteLine($"<----- Title: {item.Title}, Link: {item.Link}, Summary: {item.Description}, PubDate: {item.PubDate}");
            }
            
            await db.SaveChangesAsync(cancellationToken);
        }

        public async Task RefreshAllAsync(CancellationToken cancellationToken)
        {
            Console.WriteLine("Refreshing all feeds...");
            try
            {
                var feeds = await db.Feeds.ToListAsync(cancellationToken);
                foreach (var feed in feeds)
                {
                    await RefreshAsync(feed, cancellationToken);
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error refreshing feeds: {ex.Message}");
            }
        }

        private static XNamespace MediaNamespace = "http://search.yahoo.com/mrss/";
        private static string? GetDescription(SyndicationItem item)
        {
            if (!string.IsNullOrEmpty(item.Summary?.Text))
            {
                return item.Summary.Text;
            }
            if (item.Content is TextSyndicationContent content && !string.IsNullOrEmpty(content.Text))
            {
                return content.Text;
            }
            var group = item.ElementExtensions
                .Where(e => e.OuterName == "group" && e.OuterNamespace == MediaNamespace.NamespaceName)
                .Select(e => e.GetObject<XElement>())
                .FirstOrDefault();

            return group?.Element(MediaNamespace + "description")?.Value;
        }

    }
}
