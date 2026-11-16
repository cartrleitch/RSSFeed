using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Models;
using RSSFeed.Server.Data;

[Route("api/[controller]")]
[ApiController]
public class RSSItemsController : ControllerBase
{
    private readonly AppDbContext _context;
    public RSSItemsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/RSSItem
    [HttpGet]
    public async Task<ActionResult<IEnumerable<RSSItem>>> GetRSSItem()
    {
        return await _context.RSSItems.ToListAsync();
    }

    // GET: api/RSSItem/5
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

    // GET: api/RSSItem/Feed/5
    [HttpGet("Feed/{feedId}")]
    public async Task<ActionResult<IEnumerable<RSSItem>>> GetRSSItemsByFeedId(int feedId)
    {
        var rssItems = await _context.RSSItems
            .Where(item => item.FeedId == feedId)
            .OrderByDescending(item => item.PubDate)
            .ToListAsync();
        if (rssItems == null || !rssItems.Any())
        {
            return NotFound();
        }
        return rssItems;
    }

    // PUT: api/RSSItem/5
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

    // POST: api/RSSItem
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPost]
    public async Task<ActionResult<RSSItem>> PostRSSItem(RSSItem rssitem)
    {
        _context.RSSItems.Add(rssitem);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetRSSItem", new { id = rssitem.Id }, rssitem);
    }

    // DELETE: api/RSSItem/5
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
