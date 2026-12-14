using System.ServiceModel.Syndication;
using System.Xml;
using RSSFeed.Server.Data;
using RSSFeed.Server.Models;
using Microsoft.EntityFrameworkCore;
using System.Xml.Linq;

namespace RSSFeed.Server.Services
{
    public class FeedRefresher(HttpClient client, AppDbContext db, YouTubeClient youTube) : IFeedRefresher
    {
        public async Task RefreshAsync(Feed feed, CancellationToken cancellationToken)
        {
            if (YouTubeClient.TryParseLink(feed.Link, out var channelId, out var handle))
            {
                await RefreshYouTubeAsync(feed, channelId, handle, cancellationToken);
            }
            else
            {
                await RefreshRssAsync(feed, cancellationToken);
            }
        }

        private async Task RefreshYouTubeAsync(Feed feed, string? channelId, string? handle, CancellationToken cancellationToken)
        {
            string uploads;
            if (channelId is null || string.IsNullOrEmpty(feed.Title))
            {
                var channel = await youTube.GetChannelAsync(channelId, handle, cancellationToken) 
                    ?? throw new HttpRequestException("YouTube channel not found.");
                feed.Link = $"https://www.youtube.com/channel/{channel.Id}";
                feed.Title = channel.Title;
                feed.Author = channel.Title;
                feed.Description = channel.Description ?? feed.Description;
                feed.ImageUrl = channel.ImageUrl ?? feed.ImageUrl;
                uploads = channel.UploadsPlaylistId;
            }
            else
            {
                uploads = "UU" + channelId[2..]; // Convert channel ID to uploads playlist ID
            }

            var videos = await youTube.GetLatestVideosAsync(uploads, cancellationToken);
            var candidates = videos.Select(v => new RSSItem
            {
                FeedId = feed.Id,
                Title = v.Title,
                Link = $"https://www.youtube.com/watch?v={v.VideoId}",
                Author = feed.Author,
                Description = v.Description,
                ThumbnailUrl = v.ThumbnailUrl,
                PubDate = v.PublishedAt,
                DurationSeconds = v.Duration.HasValue ? (int)v.Duration.Value.TotalSeconds : null,
                FeedGuid = $"yt:video:{v.VideoId}",
            });

            await SaveNewItemsAsync(feed, candidates, cancellationToken);
        }

        private async Task RefreshRssAsync(Feed feed, CancellationToken cancellationToken){
            using var request = new HttpRequestMessage(HttpMethod.Get, feed.Link);

            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();

            await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
            var reader = XmlReader.Create(stream, new XmlReaderSettings { Async = true });
            var syndicationFeed = SyndicationFeed.Load(reader);

            var existingGuids = await db.RSSItems
                .Where(item => item.FeedId == feed.Id)
                .Select(item => item.FeedGuid)
                .ToHashSetAsync(cancellationToken);

            feed.Title = syndicationFeed.Title?.Text ?? feed.Title;
            feed.Author = syndicationFeed.Authors.FirstOrDefault()?.Name ?? feed.Author;
            feed.Description = syndicationFeed.Description?.Text ?? feed.Description;
            feed.ImageUrl = syndicationFeed.ImageUrl?.ToString() ?? feed.ImageUrl;
            feed.LastUpdated = syndicationFeed.LastUpdatedTime.UtcDateTime;

            var candidates = syndicationFeed.Items
                .Select(item => new RSSItem
                {
                    FeedId = feed.Id,
                    Title = item.Title.Text,
                    Link = item.Links.FirstOrDefault()?.Uri.ToString() ?? string.Empty,
                    Author = item.Authors.FirstOrDefault()?.Name,
                    Description = GetDescription(item),
                    ThumbnailUrl = GetThumbnailUrl(item),
                    PubDate = item.PublishDate.UtcDateTime,
                    FeedGuid = item.Id ?? item.Links.FirstOrDefault()?.Uri.ToString() ?? string.Empty
                });

            await SaveNewItemsAsync(feed, candidates, cancellationToken);

        }

        private async Task SaveNewItemsAsync(Feed feed, IEnumerable<RSSItem> candidates, CancellationToken cancellationToken)
        {
            var existing = await db.RSSItems
                .Where(i => i.FeedId == feed.Id)
                .Select(i => i.FeedGuid)
                .ToHashSetAsync(cancellationToken);
            var items = candidates
                .Where(i => !existing.Contains(i.FeedGuid))
                .DistinctBy(i => i.FeedGuid)
                .ToList();

            var guids = items.Select(i => i.FeedGuid).ToList();
            var soloItems = await db.RSSItems
                .Where(i => i.FeedId == null && guids.Contains(i.FeedGuid))
                .ToDictionaryAsync(i => i.FeedGuid, cancellationToken);

            var newItems = new List<RSSItem>();
            foreach (var item in items)
            {
                if (soloItems.TryGetValue(item.FeedGuid, out var soloItem))
                {
                    soloItem.FeedId = feed.Id;
                }
                else
                {
                    newItems.Add(item);
                }
            }

            db.RSSItems.AddRange(newItems);
            feed.LastFetched = DateTime.UtcNow;
            await db.SaveChangesAsync(cancellationToken);
        }

        public async Task RefreshAllAsync(CancellationToken cancellationToken)
        {
            Console.WriteLine("Refreshing all feeds...");
            var feeds = await db.Feeds.ToListAsync(cancellationToken);
            foreach (var feed in feeds)
            {
                try
                {
                    await RefreshAsync(feed, cancellationToken);
                    await Task.Delay(1000, cancellationToken); // Delay to avoid overwhelming the server
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"Error refreshing feed {feed.Link}: {ex.Message}");
                }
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
            // Check for media:group/media:description element in the item extensions
            var group = item.ElementExtensions
                .Where(e => e.OuterName == "group" && e.OuterNamespace == MediaNamespace.NamespaceName)
                .Select(e => e.GetObject<XElement>())
                .FirstOrDefault();

            return group?.Element(MediaNamespace + "description")?.Value;
        }

        private static string? GetThumbnailUrl(SyndicationItem item)
        {
            // Check for media:thumbnail or media:group/media:thumbnail elements in the item extensions
            var extensions = item.ElementExtensions
                .Where(e => e.OuterNamespace == MediaNamespace.NamespaceName)
                .Select(e => e.GetObject<XElement>())
                .ToList();

            // Look for media:thumbnail or media:group/media:thumbnail elements
            var thumbnail = extensions.FirstOrDefault(e => e.Name == MediaNamespace + "thumbnail")
                ?? extensions.FirstOrDefault(e => e.Name == MediaNamespace + "group")
                    ?.Element(MediaNamespace + "thumbnail");

            if (thumbnail?.Attribute("url")?.Value is { Length: > 0 } url)
            {
                return url;
            }

            return item.Links
                .FirstOrDefault(link => link.RelationshipType == "enclosure" && link.MediaType?
                .StartsWith("image/") == true)?.Uri
                .ToString();
        }

    }
}
