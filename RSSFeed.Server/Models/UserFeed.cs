namespace RSSFeed.Server.Models
{
    public class UserFeed
    {
        public int Id { get; set; }
        public required string UserId { get; set; }
        public int FeedId { get; set; }
    }
}
