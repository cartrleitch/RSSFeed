using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Data;
using RSSFeed.Server.Models;
using RSSFeed.Server.Services;
using System.Security.Claims;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class FeedsController : ControllerBase
{
    public record CreateFeedRequest(string Link);
    private readonly AppDbContext _context;
    private readonly IFeedRefresher _feedRefresher;
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private IQueryable<Feed> VisibleFeeds => _context.Feeds.Where(f => _context.UserFeeds.Any(uf => uf.FeedId == f.Id && uf.UserId == UserId));
    public FeedsController(AppDbContext context, IFeedRefresher feedRefresher)
    {
        _context = context;
        _feedRefresher = feedRefresher;
    }

    // GET: api/feeds
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Feed>>> GetFeed()
    {
        return await VisibleFeeds.ToListAsync();
    }

    // GET: api/feeds/5
    [HttpGet("{id}")]
    public async Task<ActionResult<Feed>> GetFeed(int id)
    {
        var feed = await VisibleFeeds.FirstOrDefaultAsync(f => f.Id == id);

        if (feed == null)
        {
            return NotFound();
        }

        return feed;
    }

    // GET: api/feeds/5/rssitems
    [HttpGet("{id}/rssitems")]
    public async Task<ActionResult<IEnumerable<RSSItem>>> GetRSSItemsByFeedId(int id)
    {
        if (!await VisibleFeeds.AnyAsync(f => f.Id == id))
        {
            return NotFound();
        }

        var rssItems = await _context.RSSItems
            .Where(item => item.FeedId == id)
            .OrderByDescending(item => item.PubDate)
            .ToListAsync();

        if (rssItems == null || !rssItems.Any())
        {
            return NotFound();
        }
        return rssItems;
    }

    // POST: api/feeds
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPost]
    public async Task<ActionResult<Feed>> PostFeed(CreateFeedRequest request)
    {
        if (!Uri.TryCreate(request.Link?.Trim(), UriKind.Absolute, out var uri) 
            || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return BadRequest("Invalid URL.");
        }

        var link = uri.ToString();

        var existingFeed = await _context.Feeds.FirstOrDefaultAsync(f => f.Link == link);

        if (existingFeed != null)
        {
            return await SubscribeAsync(existingFeed);
        }

        var feed = new Feed
        {
            Link = uri.ToString(),
            DateAdded = DateTime.UtcNow
        };

        _context.Feeds.Add(feed);
        await _context.SaveChangesAsync();

        try
        {
            await _feedRefresher.RefreshAsync(feed, HttpContext.RequestAborted);
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Xml.XmlException)
        {
            _context.Feeds.Remove(feed);
            await _context.SaveChangesAsync();
            return BadRequest($"Could not access that feed: {ex.Message}");
        }

        // If refreshing changed YouTube handle URL to channel URL, check for duplicates and subscribe to the existing feed instead
        var duplicate = await _context.Feeds.FirstOrDefaultAsync(f => f.Link == feed.Link && f.Id != feed.Id);
        if (duplicate != null)
        {
            _context.Feeds.Remove(feed);
            _context.RSSItems.RemoveRange(_context.RSSItems.Where(i => i.FeedId == feed.Id));
            await _context.SaveChangesAsync();
            return await SubscribeAsync(duplicate);
        }

        return await SubscribeAsync(feed);
    }

    // POST: api/feeds/{id}/refresh
    [HttpPost("{id}/refresh")]
    public async Task<ActionResult<Feed>> RefreshFeed(int id)
    {
        var feed = await VisibleFeeds.FirstOrDefaultAsync(f => f.Id == id);
        if (feed == null)
        {
            return NotFound();
        }
        if ((DateTime.UtcNow - feed.LastFetched).TotalMinutes < 1)
        {
            return BadRequest("Feed was refreshed less than 1 minute ago.");
        }

        try
        {
            await _feedRefresher.RefreshAsync(feed, HttpContext.RequestAborted);
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Xml.XmlException)
        {
            return BadRequest($"Could not access that feed: {ex.Message}");
        }

        return Ok(feed);
    }

    // DELETE: api/feeds/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteFeed(int? id)
    {
        var subscribedFeed = await _context.UserFeeds.FirstOrDefaultAsync(uf => uf.FeedId == id && uf.UserId == UserId);
        if (subscribedFeed == null)
        {
            return NotFound();
        }

        var myLinks = _context.RSSItemTags.Where(l =>
        _context.Tags.Any(t => t.Id == l.TagId && t.UserId == UserId) &&
        _context.RSSItems.Any(i => i.Id == l.RSSItemId && i.FeedId == id));
        
        _context.RSSItemTags.RemoveRange(myLinks);
        _context.UserFeeds.Remove(subscribedFeed);
        await _context.SaveChangesAsync();

        if (!await _context.UserFeeds.AnyAsync(uf => uf.FeedId == id))
        {
            _context.RSSItems.RemoveRange(_context.RSSItems.Where(i => i.FeedId == id));
            _context.Feeds.RemoveRange(_context.Feeds.Where(f => f.Id == id));
            await _context.SaveChangesAsync();
        }

        return NoContent();
    }

    private async Task<ActionResult<Feed>> SubscribeAsync(Feed feed)
    {
        if (!await _context.UserFeeds.AnyAsync(uf => uf.FeedId == feed.Id && uf.UserId == UserId))
        {
            var userFeed = new UserFeed
            {
                FeedId = feed.Id,
                UserId = UserId
            };
            _context.UserFeeds.Add(userFeed);
            await _context.SaveChangesAsync();
        }
        return CreatedAtAction("GetFeed", new { id = feed.Id }, feed);
    }
}
