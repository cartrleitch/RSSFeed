using Microsoft.Extensions.Options;
using RSSFeed.Server.Services;
using System.Net;

namespace RSSFeed.Server.Tests
{
    [TestClass]
    public class YouTubeClientTests
    {
        static YouTubeClient Create(StubHandler h, string key = "k") =>
        new(new HttpClient(h) { BaseAddress = new Uri("https://www.googleapis.com/youtube/v3/") },
            Options.Create(new YouTubeOptions { ApiKey = key }));

        [TestMethod]
        public async Task GetChannelAsync_ThrowsWhenApiKeyMissing()
        {
            var sut = Create(new StubHandler(_ => TestHelpers.Ok("{}")), key: "");
            await Assert.ThrowsExactlyAsync<InvalidOperationException>(
                () => sut.GetChannelAsync("UC1", null, CancellationToken.None));
        }

        [TestMethod]
        public async Task GetChannelAsync_ReturnsNullWhenNoItems()
        {
            var sut = Create(new StubHandler(_ => TestHelpers.Ok("""{"items":[]}""")));
            Assert.IsNull(await sut.GetChannelAsync("UC1", null, CancellationToken.None));
        }

        [TestMethod]
        public async Task GetChannelAsync_MapsFields_AndSendsKeyAndHandleFilter()
        {
            var handler = new StubHandler(_ => TestHelpers.Ok("""
            {"items":[{"id":"UC1","snippet":{"title":"T","description":"D",
              "thumbnails":{"default":{"url":"d"},"high":{"url":"h"}}},
              "contentDetails":{"relatedPlaylists":{"uploads":"UU1"}}}]}
            """));
            var ch = await Create(handler).GetChannelAsync(null, "@x", CancellationToken.None);

            Assert.AreEqual(new YouTubeChannel("UC1", "T", "D", "h", "UU1"), ch);
            var req = handler.Requests.Single();
            Assert.AreEqual("k", req.Headers.GetValues("x-goog-api-key").Single());
            StringAssert.Contains(req.RequestUri!.Query, "forHandle=%40x");
        }

        [TestMethod]
        public async Task GetLatestVideosAsync_SkipsNoThumbnail_PrefersMaxres_FallsBackToPublishedAt()
        {
            var sut = Create(new StubHandler(_ => TestHelpers.Ok("""
            {"items":[
              {"snippet":{"title":"a","publishedAt":"2026-01-02T00:00:00Z",
                 "thumbnails":{"default":{"url":"d"},"maxres":{"url":"m"}}},
               "contentDetails":{"videoId":"v1"}},
              {"snippet":{"title":"b","publishedAt":"2026-01-01T00:00:00Z","thumbnails":{}},
               "contentDetails":{"videoId":"v2"}}]}
            """)));

            var videos = await sut.GetLatestVideosAsync("UU1", CancellationToken.None);

            var v = videos.Single();
            Assert.AreEqual("v1", v.VideoId);
            Assert.AreEqual("m", v.ThumbnailUrl);
            Assert.AreEqual(new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc), v.PublishedAt);
        }

        [TestMethod]
        public async Task GetChannelAsync_ThrowsOnHttpError()
        {
            var sut = Create(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.Forbidden)));
            await Assert.ThrowsExactlyAsync<HttpRequestException>(
                () => sut.GetChannelAsync("UC1", null, CancellationToken.None));
        }
    }
}
