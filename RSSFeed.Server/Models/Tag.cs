using Org.BouncyCastle.Bcpg;

namespace RSSFeed.Server.Models
{
    public class Tag
    {
        public Guid Id { get; set; }
        public required string Name { get; set; }
        public required string UserId { get; set; }

    }
}
