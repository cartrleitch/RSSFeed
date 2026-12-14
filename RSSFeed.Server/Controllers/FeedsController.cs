using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Data;
using RSSFeed.Server.Models;
using RSSFeed.Server.Services;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class FeedsController : ControllerBase
{
    public record CreateFeedRequest(string Link);
    private readonly AppDbContext _context;
    private readonly IFeedRefresher _feedRefresher;
    public FeedsController(AppDbContext context, IFeedRefresher feedRefresher)
    {
        _context = context;
        _feedRefresher = feedRefresher;
    }

    // GET: api/feeds
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Feed>>> GetFeed()
    {
        return await _context.Feeds.ToListAsync();
    }

    // GET: api/feeds/5
    [HttpGet("{id}")]
    public async Task<ActionResult<Feed>> GetFeed(int id)
    {
        var feed = await _context.Feeds.FindAsync(id);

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
    // PUT: api/feeds/5
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPut("{id}")]
    public async Task<IActionResult> PutFeed(int? id, Feed feed)
    {
        if (id != feed.Id)
        {
            return BadRequest();
        }

        _context.Entry(feed).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!FeedExists(id))
            {
                return NotFound();
            }
            else
            {
                throw;
            }
        }

        return NoContent();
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

        return CreatedAtAction("GetFeed", new { id = feed.Id }, feed);
    }

    // POST: api/feeds/{id}/refresh
    [HttpPost("{id}/refresh")]
    public async Task<ActionResult<Feed>> RefreshFeed(int id)
    {
        var feed = await _context.Feeds.FindAsync(id);
        if (feed == null)
        {
            return NotFound();
        }

        await _feedRefresher.RefreshAsync(feed, HttpContext.RequestAborted);

        return Ok(feed);
    }

    // DELETE: api/feeds/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteFeed(int? id)
    {
        var feed = await _context.Feeds.FindAsync(id);
        if (feed == null)
        {
            return NotFound();
        }

        var rssItems = _context.RSSItems.Where(i => i.FeedId == id);
        _context.RSSItems.RemoveRange(rssItems);

        _context.Feeds.Remove(feed);
        
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private bool FeedExists(int? id)
    {
        return _context.Feeds.Any(e => e.Id == id);
    }
}
