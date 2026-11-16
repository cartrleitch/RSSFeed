using System.ServiceModel.Syndication;
using System.Xml;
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
            var reader = XmlReader.Create(stream, new XmlReaderSettings { Async = true });
            var syndicationFeed = SyndicationFeed.Load(reader);

            var items = syndicationFeed.Items
                .Select(item => new RSSItem
                {
                    Title = item.Title.Text,
                    Link = item.Links.FirstOrDefault()?.Uri.ToString() ?? string.Empty,
                    Description = item.Summary?.Text,
                    PubDate = item.PublishDate.UtcDateTime,
                    FeedGuid = item.Id ?? item.Links.FirstOrDefault()?.Uri.ToString() ?? string.Empty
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

        public async Task RefreshAllAsync(CancellationToken cancellationToken)
        {
            Console.WriteLine("Refreshing all feeds...");
            await RefreshAsync(new Feed { Title = "Test", Link = "https://www.youtube.com/feeds/videos.xml?channel_id=UC-lHJZR3Gqxm24_Vd_AJ5Yw" }, cancellationToken);
        }

    }
}
