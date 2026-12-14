namespace RSSFeed.Server.Services
{
    public class EmailOptions
    {
        public string Host { get; set; } = "";
        public int Port { get; set; } = 587;
        public string? Username { get; set; }
        public string? Password { get; set; }
        public string FromAddress { get; set; } = "";
        public string FromName { get; set; } = "Et Cetera RSS";
        public bool UseStartTls { get; set; } = false;
        public string AppBaseUrl { get; set; } = "http://localhost:8080";
    }
}
