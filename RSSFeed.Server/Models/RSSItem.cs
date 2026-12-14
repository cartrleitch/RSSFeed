namespace RSSFeed.Server.Models
{
    public class RSSItem
    {
        public int Id { get; set; }
        public required string FeedGuid { get; set; }
        public required string Title { get; set; }
        public string? Author { get; set; }
        public required string Link { get; set; }
        public string? Description { get; set; }
        public string? ThumbnailUrl { get; set; }
        public int? DurationSeconds { get; set; }
        public int? FeedId { get; set; }
        public string? UserId { get; set; }
        public DateTime PubDate { get; set; }
    }
}
