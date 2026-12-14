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
public class RSSItemsController : ControllerBase
{
    private readonly AppDbContext _context;
    public record ImportItemRequest(string Url, Guid? TagId);
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private IQueryable<RSSItem> VisibleItems => _context.RSSItems.Where(i => 
    (i.FeedId != null && _context.UserFeeds.Any(uf => uf.FeedId == i.FeedId && uf.UserId == UserId)) 
    || (i.FeedId == null && i.UserId == UserId));

    public RSSItemsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/rssitems
    [HttpGet]
    public async Task<ActionResult<IEnumerable<RSSItem>>> GetRSSItem()
    {
        return await VisibleItems.Where(i => i.FeedId != null).ToListAsync();
    }

    // GET: api/rssitems/5
    [HttpGet("{id}")]
    public async Task<ActionResult<RSSItem>> GetRSSItem(int id)
    {
        var rssitem = await VisibleItems.FirstOrDefaultAsync(i => i.Id == id);

        if (rssitem == null)
        {
            return NotFound();
        }

        return rssitem;
    }

    // POST: api/rssitems/from-url
    [HttpPost("from-url")]
    public async Task<ActionResult<RSSItem>> ImportFromUrl(ImportItemRequest request, [FromServices] SoloItemImporter importer)
    {
       try
        {
            var item = await importer.ImportAsync(request.Url, request.TagId, UserId, HttpContext.RequestAborted);
            if (item is null)
            {
                return NotFound();
            }
            return CreatedAtAction("GetRSSItem", new { id = item.Id }, item);
        
        }
        catch (ArgumentException ex)
        {
            return BadRequest(ex.Message);
        }
        catch (HttpRequestException ex)
        {
            return StatusCode(502, $"Error fetching data from YouTube: {ex.Message}");
        }
    }

    // DELETE: api/rssitems/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteRSSItem(int? id)
    {
        var rssitem = await _context.RSSItems.FirstOrDefaultAsync(i => i.Id == id && i.FeedId == null && i.UserId == UserId);
        if (rssitem == null)
        {
            return NotFound();
        }

        _context.RSSItems.Remove(rssitem);
        await _context.SaveChangesAsync();

        return NoContent();
    }
}
