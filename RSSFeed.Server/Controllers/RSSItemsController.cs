using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Models;
using RSSFeed.Server.Data;

[Route("api/[controller]")]
[ApiController]
public class RSSItemsController : ControllerBase
{
    private readonly AppDbContext _context;
    public record CreateItemRequest(string Title, string Link, string? Description, string? ThumbnailUrl, int? TagId);

    public RSSItemsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/rssitems
    [HttpGet]
    public async Task<ActionResult<IEnumerable<RSSItem>>> GetRSSItem()
    {
        return await _context.RSSItems.Where(i => i.FeedId != null).ToListAsync();
    }

    // GET: api/rssitems/5
    [HttpGet("{id}")]
    public async Task<ActionResult<RSSItem>> GetRSSItem(int id)
    {
        var rssitem = await _context.RSSItems.FindAsync(id);

        if (rssitem == null)
        {
            return NotFound();
        }

        return rssitem;
    }

    // PUT: api/rssitems/5
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPut("{id}")]
    public async Task<IActionResult> PutRSSItem(int? id, RSSItem rssitem)
    {
        if (id != rssitem.Id)
        {
            return BadRequest();
        }

        _context.Entry(rssitem).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!RSSItemExists(id))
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

    // POST: api/rssitems
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPost]
    public async Task<ActionResult<RSSItem>> PostRSSItem(RSSItem rssitem)
    {
        _context.RSSItems.Add(rssitem);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetRSSItem", new { id = rssitem.Id }, rssitem);
    }

    // POST: api/rssitems/solo
    [HttpPost("solo")]
    public async Task<ActionResult<RSSItem>> PostSoloRSSItem(CreateItemRequest request)
    {
        var rssitem = new RSSItem
        {
            FeedGuid = Guid.NewGuid().ToString(),
            Title = request.Title,
            Link = request.Link,
            Description = request.Description,
            ThumbnailUrl = request.ThumbnailUrl,
            FeedId = null,
            PubDate = DateTime.UtcNow
        };
        _context.RSSItems.Add(rssitem);
        await _context.SaveChangesAsync();
        if (request.TagId.HasValue)
        {
            var tagExists = await _context.Tags.AnyAsync(t => t.Id == request.TagId.Value);
            if (tagExists)
            {
                var rssItemTag = new RSSItemTag
                {
                    RSSItemId = rssitem.Id,
                    TagId = request.TagId.Value
                };
                _context.RSSItemTags.Add(rssItemTag);
                await _context.SaveChangesAsync();
            }
        }
        return CreatedAtAction("GetRSSItem", new { id = rssitem.Id }, rssitem);
    }

    // DELETE: api/rssitems/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteRSSItem(int? id)
    {
        var rssitem = await _context.RSSItems.FindAsync(id);
        if (rssitem == null)
        {
            return NotFound();
        }

        _context.RSSItems.Remove(rssitem);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private bool RSSItemExists(int? id)
    {
        return _context.RSSItems.Any(e => e.Id == id);
    }
}
