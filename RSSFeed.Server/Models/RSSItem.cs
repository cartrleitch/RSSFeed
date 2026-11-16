namespace RSSFeed.Server.Models
{
    public class RSSItem
    {
        public int Id { get; set; }
        public required string FeedGuid { get; set; }
        public required string Title { get; set; }
        public required string Link { get; set; }
        public string? Description { get; set; }
        public int FeedId { get; set; }
        public Feed Feed { get; set; } = null!;
        public DateTime PubDate { get; set; }
    }
}
