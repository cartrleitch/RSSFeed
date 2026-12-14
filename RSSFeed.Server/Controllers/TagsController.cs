using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Models;
using RSSFeed.Server.Data;
using Microsoft.AspNetCore.Authorization;
using Org.BouncyCastle.Security;
using System.Security.Claims;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class TagsController : ControllerBase
{
    private readonly AppDbContext _context;
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    private IQueryable<Tag> MyTags => _context.Tags.Where(t => t.UserId == UserId);
    public TagsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/tags
    [HttpGet]
    public async Task<ActionResult<IEnumerable<Tag>>> GetTag()
    {
        return await MyTags.ToListAsync();
    }

    // GET: api/tags/5
    [HttpGet("{id}")]
    public async Task<ActionResult<Tag>> GetTag(int id)
    {
        var tag = await MyTags.FirstOrDefaultAsync(t => t.Id == id);

        if (tag == null)
        {
            return NotFound();
        }

        return tag;
    }

    // PUT: api/Tag/5
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPut("{id}")]
    public async Task<IActionResult> PutTag(int? id, Tag tag)
    {
        if (id != tag.Id)
        {
            return BadRequest();
        }

        _context.Entry(tag).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!TagExists(id))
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

    // POST: api/Tag
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPost]
    public async Task<ActionResult<Tag>> PostTag(Tag tag)
    {
        var name = tag.Name?.Trim();
        if (string.IsNullOrEmpty(name))
        {
            return BadRequest("Tag name cannot be empty.");
        }

        var existingTag = await MyTags.FirstOrDefaultAsync(t => t.Name.ToLower() == name.ToLower());
        if (existingTag != null)
        {
            return existingTag;
        }

        var newTag = new Tag { Name = name, UserId = UserId };

        _context.Tags.Add(newTag);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetTag", new { id = newTag.Id }, newTag);
    }

    // DELETE: api/Tag/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteTag(int? id)
    {
        var tag = await MyTags.FirstOrDefaultAsync(t => t.Id == id);
        if (tag == null)
        {
            return NotFound();
        }

        // Lock solo items rows
        await using var transaction = await _context.Database.BeginTransactionAsync();

        var soloItemsQuery = _context.Database.IsNpgsql() ? _context.RSSItems
        .FromSqlInterpolated($"""
            SELECT * FROM "RSSItems"
            WHERE "FeedId" IS NULL
              AND "Id" IN (SELECT "RSSItemId" FROM "RSSItemTags" WHERE "TagId" = {tag.Id})
              AND "UserId" = {UserId}
            FOR UPDATE
            """)
        : _context.RSSItems.Where(item => item.FeedId == null && _context.RSSItemTags.Any(t => t.RSSItemId == item.Id && t.TagId == tag.Id));

        var soloItems = await soloItemsQuery.ToListAsync();

        var soloItemIds = soloItems.Select(item => item.Id).ToList();
        var itemsWithOtherTags = await _context.RSSItemTags
            .Where(t => soloItemIds.Contains(t.RSSItemId) && t.TagId != tag.Id)
            .Select(t => t.RSSItemId)
            .ToListAsync();

        _context.RSSItems.RemoveRange(soloItems.Where(item => !itemsWithOtherTags.Contains(item.Id)));

        _context.Tags.Remove(tag);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return NoContent();
    }

    private bool TagExists(int? id)
    {
        return _context.Tags.Any(e => e.Id == id);
    }
}
