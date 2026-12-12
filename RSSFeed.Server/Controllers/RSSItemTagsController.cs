using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Models;
using RSSFeed.Server.Data;

[Route("api/[controller]")]
[ApiController]
public class RSSItemTagsController : ControllerBase
{
    private readonly AppDbContext _context;
    public RSSItemTagsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/RSSItemTag
    [HttpGet]
    public async Task<ActionResult<IEnumerable<RSSItemTag>>> GetRSSItemTag()
    {
        return await _context.RSSItemTags.ToListAsync();
    }

    // GET: api/RSSItemTag/5
    [HttpGet("{id}")]
    public async Task<ActionResult<RSSItemTag>> GetRSSItemTag(int id)
    {
        var rssitemtag = await _context.RSSItemTags.FindAsync(id);

        if (rssitemtag == null)
        {
            return NotFound();
        }

        return rssitemtag;
    }

    // GET: api/RSSItemTag/rssitem/5
    [HttpGet("rssitem/{rssItemId}")]
    public async Task<ActionResult<IEnumerable<RSSItemTag>>> GetRSSItemTagsByRSSItemId(int rssItemId)
    {
        var rssItemTags = await _context.RSSItemTags.Where(t => t.RSSItemId == rssItemId).ToListAsync();

        if (rssItemTags == null || rssItemTags.Count == 0)
        {
            return NotFound();
        }

        return rssItemTags;
    }

    // GET: api/RSSItemTag/tag/5
    [HttpGet("tag/{tagId}")]
    public async Task<ActionResult<IEnumerable<RSSItemTag>>> GetRSSItemTagsByTagId(int tagId)
    {
        var rssItemTags = await _context.RSSItemTags.Where(t => t.TagId == tagId).ToListAsync();
        if (rssItemTags == null || rssItemTags.Count == 0)
        {
            return NotFound();
        }
        return rssItemTags;
    }

    // GET: api/RSSItemTag/5/rssitem
    [HttpGet("{id}/rssitem")]
    public async Task<ActionResult<IEnumerable<RSSItem>>> GetRSSItemsByTagId(int tagId)
    {
        var filteredRSSItemTags = await _context.RSSItemTags.Where(t => t.TagId == tagId).ToListAsync();
        if (filteredRSSItemTags == null || filteredRSSItemTags.Count == 0)
        {
            return NotFound();
        }
        var rssItems = await _context.RSSItems.Where(r => filteredRSSItemTags.Select(t => t.RSSItemId).Contains(r.Id)).ToListAsync();
        if (rssItems == null || rssItems.Count == 0)
        {
            return NotFound();
        }
        return rssItems;
    }

    // PUT: api/RSSItemTag/5
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPut("{id}")]
    public async Task<IActionResult> PutRSSItemTag(int? id, RSSItemTag rssitemtag)
    {
        if (id != rssitemtag.Id)
        {
            return BadRequest();
        }

        _context.Entry(rssitemtag).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!RSSItemTagExists(id))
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

    // POST: api/RSSItemTag
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPost]
    public async Task<ActionResult<RSSItemTag>> PostRSSItemTag(RSSItemTag rssitemtag)
    {
        _context.RSSItemTags.Add(rssitemtag);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetRSSItemTag", new { id = rssitemtag.Id }, rssitemtag);
    }

    // DELETE: api/RSSItemTag/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteRSSItemTag(int? id)
    {
        var rssitemtag = await _context.RSSItemTags.FindAsync(id);
        if (rssitemtag == null)
        {
            return NotFound();
        }

        _context.RSSItemTags.Remove(rssitemtag);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private bool RSSItemTagExists(int? id)
    {
        return _context.RSSItemTags.Any(e => e.Id == id);
    }
}
