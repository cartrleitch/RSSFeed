using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Data;
using RSSFeed.Server.Models;
using System.Security.Claims;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class RSSItemTagsController : ControllerBase
{
    private readonly AppDbContext _context;
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private IQueryable<Tag> MyTags => _context.Tags.Where(t => t.UserId == UserId);
    private IQueryable<RSSItemTag> MyLinks => _context.RSSItemTags.Where(t => _context.Tags.Any(tag => tag.Id == t.TagId && tag.UserId == UserId));
    private IQueryable<RSSItem> VisibleItems => _context.RSSItems.Where(i => i.FeedId != null || i.UserId == UserId);
    public RSSItemTagsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/RSSItemTag
    [HttpGet]
    public async Task<ActionResult<IEnumerable<RSSItemTag>>> GetRSSItemTag()
    {
        return await MyLinks.ToListAsync();
    }

    // GET: api/RSSItemTag/5
    [HttpGet("{id}")]
    public async Task<ActionResult<RSSItemTag>> GetRSSItemTag(int id)
    {
        var rssitemtag = await MyLinks.FirstOrDefaultAsync(t => t.Id == id);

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
        var rssItemTags = await MyLinks.Where(t => t.RSSItemId == rssItemId).ToListAsync();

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
        var rssItemTags = await MyLinks.Where(t => t.TagId == tagId).ToListAsync();
        if (rssItemTags == null || rssItemTags.Count == 0)
        {
            return NotFound();
        }
        return rssItemTags;
    }

    // GET: api/RSSItemTag/tag/5/rssitems
    [HttpGet("tag/{tagId}/rssitems")]
    public async Task<ActionResult<IEnumerable<RSSItem>>> GetRSSItemsByTagId(int tagId)
    {
        return await MyLinks
        .Where(t => t.TagId == tagId)
        .Join(VisibleItems, t => t.RSSItemId, i => i.Id, (t, i) => i)
        .OrderByDescending(i => i.PubDate)
        .ToListAsync();
    }

    // POST: api/RSSItemTag
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPost]
    public async Task<ActionResult<RSSItemTag>> PostRSSItemTag(RSSItemTag rssitemtag)
    {
        if (!await MyTags.AnyAsync(t => t.Id == rssitemtag.TagId) || !await VisibleItems.AnyAsync(i => i.Id == rssitemtag.RSSItemId))
        {
            return NotFound();
        }

        var existingRSSItemTag = await _context.RSSItemTags
            .FirstOrDefaultAsync(t => t.RSSItemId == rssitemtag.RSSItemId && t.TagId == rssitemtag.TagId);

        if (existingRSSItemTag != null)
        {
            return existingRSSItemTag;
        }

        var newRSSItemTag = new RSSItemTag
        {
            RSSItemId = rssitemtag.RSSItemId,
            TagId = rssitemtag.TagId
        };

        _context.RSSItemTags.Add(newRSSItemTag);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetRSSItemTag", new { id = newRSSItemTag.Id }, newRSSItemTag);
    }

    // DELETE: api/RSSItemTag/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteRSSItemTag(int? id)
    {
        var rssitemtag = await MyLinks.FirstOrDefaultAsync(t => t.Id == id);
        if (rssitemtag == null)
        {
            return NotFound();
        }

        await using var transaction = await _context.Database.BeginTransactionAsync();

        // Lock row to prevent race condition, ensure Postgres is used
        if (_context.Database.IsNpgsql())
        {
            await _context.Database.ExecuteSqlInterpolatedAsync(
                $"""SELECT 1 FROM "RSSItems" WHERE "Id" = {rssitemtag.RSSItemId} FOR UPDATE""");
        }

        var associatedRSSItem = await _context.RSSItems.FindAsync(rssitemtag.RSSItemId);
        var isLastTag = !await _context.RSSItemTags.AnyAsync(t => t.RSSItemId == rssitemtag.RSSItemId && t.Id != rssitemtag.Id);

        if (associatedRSSItem != null && associatedRSSItem.FeedId == null && isLastTag)
        {
            _context.RSSItems.Remove(associatedRSSItem);
        }
        else
        {
            _context.RSSItemTags.Remove(rssitemtag);
        }

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return NoContent();
    }

    private bool RSSItemTagExists(int? id)
    {
        return _context.RSSItemTags.Any(e => e.Id == id);
    }
}
