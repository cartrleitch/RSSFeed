using RSSFeed.Server.Models;

namespace RSSFeed.Server.Services
{
    public interface IFeedRefresher
    {
        Task RefreshAsync(Feed feed, CancellationToken cancellationToken);
        Task RefreshAllAsync(CancellationToken cancellationToken);
    }
}
