using Microsoft.EntityFrameworkCore;
using Org.BouncyCastle.Bcpg;
using RSSFeed.Server.Data;
using RSSFeed.Server.Models;

namespace RSSFeed.Server.Services
{
    public class SoloItemImporter(AppDbContext context, YouTubeClient youTube)
    {
        public async Task<RSSItem?> ImportAsync(string url, int? tagId, string userId, CancellationToken cancellationToken)
        {
            if (!YouTubeClient.TryParseVideoLink(url, out var videoId) || videoId is null)
            {
                throw new ArgumentException("Invalid YouTube video URL.");
            }

            if (tagId is not null && !await context.Tags.AnyAsync(t => t.Id == tagId && t.UserId == userId, cancellationToken))
            {
                throw new ArgumentException("Tag not found.");
            }

            await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

            var guid = $"yt:video:{videoId}";
            var item = await context.RSSItems.FirstOrDefaultAsync(i => i.FeedId == null && i.FeedGuid == guid && i.UserId == userId, cancellationToken);

            if (item is null)
            {
                var video = await youTube.GetVideoAsync(videoId, cancellationToken);
                if (video is null)
                {
                    return null;
                }

                item = new RSSItem
                {
                    FeedId = null,
                    FeedGuid = guid,
                    Title = video.Title,
                    Link = $"https://www.youtube.com/watch?v={video.VideoId}",
                    Author = video.ChannelTitle,
                    Description = video.Description,
                    ThumbnailUrl = video.ThumbnailUrl,
                    PubDate = video.PublishedAt,
                    DurationSeconds = video.Duration.HasValue ? (int)video.Duration.Value.TotalSeconds : null,
                    UserId = userId,
                };

                context.RSSItems.Add(item);
                await context.SaveChangesAsync(cancellationToken);
            }

            if (tagId is not null && !await context.RSSItemTags.AnyAsync(t => t.RSSItemId == item.Id && t.TagId == tagId, cancellationToken))
            {
                context.RSSItemTags.Add(new RSSItemTag { RSSItemId = item.Id, TagId = tagId.Value });
                await context.SaveChangesAsync(cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return item;
        }
    }
}
