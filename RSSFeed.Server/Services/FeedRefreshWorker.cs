namespace RSSFeed.Server.Services
{
    public class FeedRefreshWorker(IServiceScopeFactory scopeFactory, ILogger<FeedRefreshWorker> logger) : BackgroundService
    {
        private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(10);

        protected override async Task ExecuteAsync(CancellationToken stoppingToken) { 
            using var timer = new PeriodicTimer(RefreshInterval);
            do
            {
                try
                {
                    using var scope = scopeFactory.CreateScope();
                    var feedRefresher = scope.ServiceProvider.GetRequiredService<IFeedRefresher>();
                    await feedRefresher.RefreshAllAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "An error occurred while refreshing feeds.");
                }
            } while (await timer.WaitForNextTickAsync(stoppingToken));
        }

    }
}
