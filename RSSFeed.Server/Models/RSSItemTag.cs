namespace RSSFeed.Server.Models
{
    public class RSSItemTag
    {
        public int Id { get; set; }
        public int RSSItemId { get; set; }
        public Guid TagId { get; set; }
    }
}
