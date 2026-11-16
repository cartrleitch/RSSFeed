using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Models;
using RSSFeed.Server.Data;

[Route("api/[controller]")]
[ApiController]
public class FeedsController : ControllerBase
{
    private readonly AppDbContext _context;
    public FeedsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/Feed
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Feed>>> GetFeed()
    {
        return await _context.Feeds.ToListAsync();
    }

    // GET: api/Feed/5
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

    // PUT: api/Feed/5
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

    // POST: api/Feed
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPost]
    public async Task<ActionResult<Feed>> PostFeed(Feed feed)
    {
        _context.Feeds.Add(feed);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetFeed", new { id = feed.Id }, feed);
    }

    // DELETE: api/Feed/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteFeed(int? id)
    {
        var feed = await _context.Feeds.FindAsync(id);
        if (feed == null)
        {
            return NotFound();
        }

        _context.Feeds.Remove(feed);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private bool FeedExists(int? id)
    {
        return _context.Feeds.Any(e => e.Id == id);
    }
}
