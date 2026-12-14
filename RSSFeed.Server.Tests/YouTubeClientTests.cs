using Microsoft.Extensions.Options;
using RSSFeed.Server.Services;
using System.Net;
using System.Web;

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

        const string VideoJson = """
{"items":[{"id":"abc","snippet":{"title":"T","description":"D","channelTitle":"Chan",
  "publishedAt":"2026-01-02T03:04:05Z","thumbnails":{"default":{"url":"d"},"high":{"url":"h"}}},
  "contentDetails":{"duration":"PT1H2M3S"}}]}
""";

        [TestMethod]
        public async Task GetVideoAsync_MapsFields_ParsesDuration_AndRequestsContentDetails()
        {
            var handler = new StubHandler(_ => TestHelpers.Ok(VideoJson));
            var v = await Create(handler).GetVideoAsync("abc", CancellationToken.None);

            Assert.IsNotNull(v);
            Assert.AreEqual("abc", v.VideoId);
            Assert.AreEqual("T", v.Title);
            Assert.AreEqual("Chan", v.ChannelTitle);
            Assert.AreEqual("h", v.ThumbnailUrl);
            Assert.AreEqual(TimeSpan.FromSeconds(3723), v.Duration);
            Assert.AreEqual(new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc), v.PublishedAt);
            StringAssert.Contains(handler.Requests.Single().RequestUri!.Query, "part=snippet,contentDetails");
        }

        [TestMethod]
        public async Task GetVideoAsync_ReturnsNull_WhenNoItems_OrNoThumbnails()
        {
            Assert.IsNull(await Create(new StubHandler(_ => TestHelpers.Ok("""{"items":[]}""")))
                .GetVideoAsync("x", CancellationToken.None));

            Assert.IsNull(await Create(new StubHandler(_ => TestHelpers.Ok("""
        {"items":[{"snippet":{"title":"t","publishedAt":"2026-01-01T00:00:00Z","thumbnails":{}}}]}
        """))).GetVideoAsync("x", CancellationToken.None));
        }

        [TestMethod]
        public async Task GetVideoAsync_DurationIsNull_WhenMissingOrInvalid()
        {
            foreach (var details in new[] { "{}", """{"duration":"garbage"}""" })
            {
                var json = $$"""
        {"items":[{"snippet":{"title":"t","publishedAt":"2026-01-01T00:00:00Z",
          "thumbnails":{"high":{"url":"h"} } },"contentDetails":{{details}}}]}
        """;
                var v = await Create(new StubHandler(_ => TestHelpers.Ok(json))).GetVideoAsync("x", CancellationToken.None);
                Assert.IsNull(v!.Duration);
            }
        }

        [TestMethod]
        public async Task GetVideoAsync_PrefersOwnerTitle_OverChannelTitle()
        {
            const string json = """
    {"items":[{"snippet":{"title":"t","publishedAt":"2026-01-01T00:00:00Z","channelTitle":"C",
      "videoOwnerChannelTitle":"Owner","thumbnails":{"high":{"url":"h"}}}}]}
    """;
            var v = await Create(new StubHandler(_ => TestHelpers.Ok(json))).GetVideoAsync("x", CancellationToken.None);
            Assert.AreEqual("Owner", v!.ChannelTitle);
        }

        static string PlaylistJson(int count) =>
            "{\"items\":[" + string.Join(",", Enumerable.Range(0, count).Select(i =>
                $$"""{"snippet":{"title":"t{{i}}","publishedAt":"2026-01-01T00:00:00Z","thumbnails":{"high":{"url":"h"} } },"contentDetails":{"videoId":"v{{i}}"} }""")) + "]}";

        [TestMethod]
        public async Task GetLatestVideosAsync_AttachesDurations_FromBatchedCall()
        {
            var handler = new StubHandler(r => r.RequestUri!.AbsolutePath.EndsWith("/playlistItems")
                ? TestHelpers.Ok(PlaylistJson(2))
                : TestHelpers.Ok("""{"items":[{"id":"v0","contentDetails":{"duration":"PT2M5S"}}]}"""));

            var videos = await Create(handler).GetLatestVideosAsync("UU1", CancellationToken.None);

            Assert.AreEqual(TimeSpan.FromSeconds(125), videos.Single(v => v.VideoId == "v0").Duration);
            Assert.IsNull(videos.Single(v => v.VideoId == "v1").Duration);
            Assert.AreEqual(2, handler.Requests.Count);
        }

        [TestMethod]
        public async Task GetLatestVideosAsync_ChunksDurationLookups_At50Ids()
        {
            var handler = new StubHandler(r => r.RequestUri!.AbsolutePath.EndsWith("/playlistItems")
                ? TestHelpers.Ok(PlaylistJson(120))
                : TestHelpers.Ok("""{"items":[]}"""));

            await Create(handler).GetLatestVideosAsync("UU1", CancellationToken.None);

            var sizes = handler.Requests
                .Where(r => r.RequestUri!.AbsolutePath.EndsWith("/videos"))
                .Select(r => HttpUtility.ParseQueryString(r.RequestUri!.Query)["id"]!.Split(',').Length)
                .ToList();
            CollectionAssert.AreEqual(new[] { 50, 50, 20 }, sizes);
        }

        [TestMethod]
        public async Task GetLatestVideosAsync_StillReturnsVideos_WhenDurationCallFails()
        {
            var handler = new StubHandler(r => r.RequestUri!.AbsolutePath.EndsWith("/playlistItems")
                ? TestHelpers.Ok(PlaylistJson(2))
                : new HttpResponseMessage(HttpStatusCode.InternalServerError));

            var videos = await Create(handler).GetLatestVideosAsync("UU1", CancellationToken.None);

            Assert.AreEqual(2, videos.Count);
            Assert.IsTrue(videos.All(v => v.Duration is null));
        }
    }
}
