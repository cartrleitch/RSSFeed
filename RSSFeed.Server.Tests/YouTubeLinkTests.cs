using RSSFeed.Server.Services;
namespace RSSFeed.Server.Tests;

[TestClass]
public sealed class YouTubeLinkTests
{
    [TestMethod]
    [DataRow("https://www.youtube.com/@CreepPodcast", null, "@CreepPodcast")]
    [DataRow("https://www.youtube.com/channel/UC123", "UC123", null)]
    [DataRow("https://www.youtube.com/feeds/videos.xml?channel_id=UC123", "UC123", null)]
    public void TryParseLink_RecognizesYouTubeLinks(string link, string? expectedId, string? expectedHandle)
    {
        Assert.IsTrue(YouTubeClient.TryParseLink(link, out var id, out var handle));
        Assert.AreEqual(expectedId, id);
        Assert.AreEqual(expectedHandle, handle);
    }

    [TestMethod]
    public void TryParseLink_RejectsOtherSites() =>
        Assert.IsFalse(YouTubeClient.TryParseLink("https://hnrss.org/frontpage", out _, out _));
}
