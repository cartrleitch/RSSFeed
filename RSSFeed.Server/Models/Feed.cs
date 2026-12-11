namespace RSSFeed.Server.Models
{
    public class Feed
    {
        public int Id { get; set; }
        public string? FeedGuid { get; set; }
        public string Title { get; set; } = string.Empty;
        public string? Author { get; set; }
        public required string Link { get; set; }
        public string? Description { get; set; }
        public string? ImageUrl { get; set; }
        public DateTime LastUpdated { get; set; }
        public DateTime LastFetched { get; set; }
        public DateTime DateAdded { get; set; }
    }
}
