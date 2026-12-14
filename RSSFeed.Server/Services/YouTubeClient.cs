using Microsoft.Extensions.Options;
using System.Text.Json;
using System.Web;

namespace RSSFeed.Server.Services
{
    public class YouTubeOptions { public string ApiKey { get; set; } = string.Empty; }
    public record YouTubeChannel(string Id, string Title, string? Description, string? ImageUrl, string UploadsPlaylistId);
    public record YouTubeVideo(string VideoId, string Title, string? Description, string? ThumbnailUrl, DateTime PublishedAt, string? ChannelTitle = null, TimeSpan? Duration = null);
    public class YouTubeClient (HttpClient http, IOptions<YouTubeOptions> options)
    {
        public static bool TryParseLink(string link, out string? channelId, out string? handle)
        {
            channelId = handle = null;

            if (!Uri.TryCreate(link.Trim(), UriKind.Absolute, out var uri))
            {
                return false;
            }
            if (uri.Host != "youtube.com" && !uri.Host.EndsWith(".youtube.com"))
            {
                return false;
            }

            var query = HttpUtility.ParseQueryString(uri.Query);
            if (query["channel_id"] is { Length: > 0 } id)
            {
                channelId = id;
                return true;
            }

            var parts = uri.AbsolutePath.Trim('/').Split('/');

            if (parts.Length >= 2 && parts[0] == "channel")
            {
                channelId = parts[1];
                return true;
            }
            if (parts.Length >= 1 && parts[0].StartsWith('@'))
            {
                handle = parts[0];
                return true;
            }
            return false;
        }

        public static bool TryParseVideoLink(string link, out string? videoId)
        {
            videoId = null;
            if (!Uri.TryCreate(link.Trim(), UriKind.Absolute, out var uri))
            {
                return false;
            }
            if (uri.Host != "youtube.com" && !uri.Host.EndsWith(".youtube.com") && uri.Host != "youtu.be" && !uri.Host.EndsWith(".youtu.be"))
            {
                return false;
            }
            var query = HttpUtility.ParseQueryString(uri.Query);
            if (query["v"] is { Length: > 0 } id)
            {
                videoId = id;
                return true;
            }
            var parts = uri.AbsolutePath.Trim('/').Split('/');
            if (parts.Length >= 2 && parts[0] == "watch")
            {
                videoId = parts[1];
                return true;
            }
            if (parts.Length >= 1)
            {
                videoId = parts[0];
                return true;
            }
            return false;
        }

        public async Task<YouTubeChannel?> GetChannelAsync(string? channelId, string? handle, CancellationToken cancellationToken)
        {
            var filter = channelId is not null 
                ? $"id={Uri.EscapeDataString(channelId)}" 
                : $"forHandle={Uri.EscapeDataString(handle!)}";
            var root = await GetAsync($"channels?part=snippet,contentDetails&{filter}", cancellationToken);

            if (!root.TryGetProperty("items", out var items) || items.GetArrayLength() == 0)
            {
                return null;
            }

            var c = items[0];
            var snippet = c.GetProperty("snippet");

            return new YouTubeChannel(
                c.GetProperty("id").GetString()!,
                snippet.GetProperty("title").GetString()!,
                snippet.TryGetProperty("description", out var desc) ? desc.GetString() : null,
                snippet.TryGetProperty("thumbnails", out var thumbnails) ? PickProfileImage(thumbnails) : null,
                c.GetProperty("contentDetails").GetProperty("relatedPlaylists").GetProperty("uploads").GetString()!
                );
        }

        public async Task<YouTubeVideo?> GetVideoAsync(string videoId, CancellationToken cancellationToken)
        {
            var root = await GetAsync($"videos?part=snippet,contentDetails&id={Uri.EscapeDataString(videoId)}", cancellationToken);
            if (!root.TryGetProperty("items", out var items) || items.GetArrayLength() == 0)
            {
                return null;
            }
            var item = items[0];
            var snippet = item.GetProperty("snippet");
            if (!snippet.TryGetProperty("thumbnails", out var thumbnails) || !thumbnails.EnumerateObject().Any())
            {
                return null;
            }

            var published = snippet.GetProperty("publishedAt").GetDateTimeOffset();
            return new YouTubeVideo(
                videoId,
                snippet.GetProperty("title").GetString()!,
                snippet.TryGetProperty("description", out var desc) ? desc.GetString() : null,
                PickThumbnail(thumbnails),
                published.UtcDateTime,
                snippet.TryGetProperty("videoOwnerChannelTitle", out var owner) ? owner.GetString() : snippet.TryGetProperty("channelTitle", out var channelTitle) ? channelTitle.GetString() : null,
                ParseDuration(item)
            );
        }

        public async Task<List<YouTubeVideo>> GetLatestVideosAsync(string uploadsPlaylistId, CancellationToken cancellationToken)
        {
            var root = await GetAsync($"playlistItems?part=snippet,contentDetails&maxResults=50&playlistId={Uri.EscapeDataString(uploadsPlaylistId)}", cancellationToken);

            var videos = new List<YouTubeVideo>();

            foreach (var item in root.GetProperty("items").EnumerateArray())
            {
                var snippet = item.GetProperty("snippet");

                if (!snippet.TryGetProperty("thumbnails", out var thumbnails) || !thumbnails.EnumerateObject().Any())
                {
                    continue;
                }

                var published = item.GetProperty("contentDetails").TryGetProperty("videoPublishedAt", out var publishedAt) 
                    ? publishedAt.GetDateTimeOffset() 
                    : snippet.GetProperty("publishedAt").GetDateTimeOffset();

                videos.Add(new YouTubeVideo(
                    item.GetProperty("contentDetails").GetProperty("videoId").GetString()!,
                    snippet.GetProperty("title").GetString()!,
                    snippet.TryGetProperty("description", out var desc) ? desc.GetString() : null,
                    PickThumbnail(thumbnails),
                    published.UtcDateTime,
                    snippet.TryGetProperty("channelTitle", out var channelTitle) ? channelTitle.GetString() : null
                    //duration
                    ));
            }

            if (videos.Count == 0)
            {
                return videos;
            }

            try
            {
                var durations = await GetDurationsAsync(videos.Select(v => v.VideoId), cancellationToken);
                return videos.Select(v => durations.TryGetValue(v.VideoId, out var d) ? v with { Duration = d } : v).ToList();

            }
            catch (Exception ex)
            {
                Console.WriteLine($"Failed to fetch video durations: {ex.Message}");
                return videos; // Return videos without durations if the API call fails
            }
        }

        private static string? PickThumbnail(JsonElement thumbnails)
        {
            foreach (var size in new[] {"maxres", "standard", "high", "medium", "default" })
            {
                if (thumbnails.TryGetProperty(size, out var t) && t.TryGetProperty("url", out var url))
                {
                    return url.GetString();
                }
            }
            return null;
        }
        private static string? PickProfileImage(JsonElement thumbnails)
        {
            foreach (var size in new[] { "high", "medium", "default" })
            {
                if (thumbnails.TryGetProperty(size, out var t) && t.TryGetProperty("url", out var url))
                {
                    return url.GetString();
                }
            }
            return null;
        }
        private static TimeSpan? ParseDuration(JsonElement video)
        {
            if (video.TryGetProperty("contentDetails", out var contentDetails) && contentDetails.TryGetProperty("duration", out var dur) && dur.GetString() is { Length: > 0 } iso)
            {
                try
                {
                    return System.Xml.XmlConvert.ToTimeSpan(iso);
                }
                catch (FormatException)
                {
                    Console.WriteLine($"Failed to parse duration '{iso}' for video {video.GetProperty("contentDetails").GetProperty("videoId").GetString()}");
                }
            }
            return null;
        }

        private async Task<Dictionary<string, TimeSpan>> GetDurationsAsync(IEnumerable<string> videoIds, CancellationToken cancellationToken)
        {
            var result = new Dictionary<string, TimeSpan>();
            foreach (var batch in videoIds.Distinct().Chunk(50))
            {
                var ids = string.Join(',', batch.Select(Uri.EscapeDataString));
                var root = await GetAsync($"videos?part=contentDetails&id={ids}", cancellationToken);

                if (!root.TryGetProperty("items", out var items) || items.GetArrayLength() == 0)
                {
                    continue;
                }
                foreach (var item in items.EnumerateArray())
                {
                    if (item.TryGetProperty("id", out var id) && id.GetString() is { } videoId && ParseDuration(item) is { } duration)
                    {
                        try
                        {
                            result[videoId] = duration;
                        }
                        catch (FormatException)
                        {
                            Console.WriteLine($"Failed to parse duration '{duration}' for video {videoId}");
                        }
                    }
                }
            }
            return result;
        }
        private async Task<JsonElement> GetAsync(string relativeUrl, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(options.Value.ApiKey))
            {
                throw new InvalidOperationException("YouTube API key is not configured.");
            }

            using var request = new HttpRequestMessage(HttpMethod.Get, relativeUrl);
            request.Headers.Add("x-goog-api-key", options.Value.ApiKey);

            using var response = await http.SendAsync(request, cancellationToken);
            response.EnsureSuccessStatusCode();

            if (!response.IsSuccessStatusCode)
            {
                var body = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new HttpRequestException($"Youtube API {response.StatusCode}: {body}", null, response.StatusCode);
            }

            var doc = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync(cancellationToken), cancellationToken: cancellationToken);
            return doc.RootElement.Clone();
        }

    }
}
