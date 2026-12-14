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

    [TestMethod]
    [DataRow("https://www.youtube.com/watch?v=_S8SerHYCfk", "_S8SerHYCfk")]
    [DataRow("https://youtu.be/_S8SerHYCfk?si=rDPOBA5QSBWiGRNw", "_S8SerHYCfk")]
    [DataRow("https://youtu.be/_S8SerHYCfk?si=rDPOBA5QSBWiGRNw&t=100", "_S8SerHYCfk")]
    [DataRow("https://www.youtube.com/watch?v=wTcADf_HfNY", "wTcADf_HfNY")]
    [DataRow("https://youtu.be/wTcADf_HfNY?si=DADnEZfJR_2BqDTW", "wTcADf_HfNY")]
    [DataRow("https://youtu.be/wTcADf_HfNY?si=J50upjrHE5wREmdP&t=1", "wTcADf_HfNY")]
    public void TryParseLink_RecognizesYouTubeVideoLinks(string link, string? expectedVidId)
    {
        Assert.IsTrue(YouTubeClient.TryParseVideoLink(link, out var id));
        Assert.AreEqual(expectedVidId, id);
    }

    [TestMethod]
    public void TryParseLink_RejectsOtherVideoSites() =>
        Assert.IsFalse(YouTubeClient.TryParseVideoLink("https://vimeo.com/123456", out _));

    [TestMethod]
    [DataRow("https://www.youtube.com/shorts/abc123", "abc123")]
    [DataRow("https://www.youtube.com/embed/abc123", "abc123")]
    [DataRow("https://www.youtube.com/watch?v=abc123&list=PL1", "abc123")]
    public void TryParseVideoLink_RecognizesOtherVideoForms(string link, string expected)
    {
        Assert.IsTrue(YouTubeClient.TryParseVideoLink(link, out var id));
        Assert.AreEqual(expected, id);
    }

    [TestMethod]
    [DataRow("https://www.youtube.com/@CreepPodcast")]
    [DataRow("https://www.youtube.com/channel/UC123")]
    [DataRow("https://www.youtube.com/")]
    [DataRow("not a url")]
    public void TryParseVideoLink_RejectsNonVideoLinks(string link) =>
        Assert.IsFalse(YouTubeClient.TryParseVideoLink(link, out _));
}
