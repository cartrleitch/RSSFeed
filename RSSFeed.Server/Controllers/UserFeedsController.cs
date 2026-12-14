using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using RSSFeed.Server.Data;
using RSSFeed.Server.Models;
using System.Security.Claims;

[Route("api/[controller]")]
[ApiController]
[Authorize]
public class UserFeedsController : ControllerBase
{
    private readonly AppDbContext _context;
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

    public UserFeedsController(AppDbContext context)
    {
        _context = context;
    }

    // GET: api/UserFeed
    [HttpGet]
    public async Task<ActionResult<IEnumerable<UserFeed>>> GetUserFeed()
    {
        return await _context.UserFeeds.ToListAsync();
    }

    // GET: api/UserFeed/5
    [HttpGet("{id}")]
    public async Task<ActionResult<UserFeed>> GetUserFeed(int id)
    {
        var userfeed = await _context.UserFeeds.FindAsync(id);

        if (userfeed == null)
        {
            return NotFound();
        }

        return userfeed;
    }

    // GET: api/UserFeed/user
    [HttpGet("user")]
    public async Task<ActionResult<IEnumerable<UserFeed>>> GetUserFeedsByUserId()
    {
        var userFeeds = await _context.UserFeeds.Where(uf => uf.UserId == UserId).ToListAsync();

        if (userFeeds == null || userFeeds.Count == 0)
        {
            return NotFound();
        }

        return userFeeds;
    }

    // PUT: api/UserFeed/5
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPut("{id}")]
    public async Task<IActionResult> PutUserFeed(int? id, UserFeed userfeed)
    {
        if (id != userfeed.Id)
        {
            return BadRequest();
        }

        _context.Entry(userfeed).State = EntityState.Modified;

        try
        {
            await _context.SaveChangesAsync();
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!UserFeedExists(id))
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

    // POST: api/UserFeed
    // To protect from overposting attacks, see https://go.microsoft.com/fwlink/?linkid=2123754
    [HttpPost]
    public async Task<ActionResult<UserFeed>> PostUserFeed(UserFeed userfeed)
    {
        _context.UserFeeds.Add(userfeed);
        await _context.SaveChangesAsync();

        return CreatedAtAction("GetUserFeed", new { id = userfeed.Id }, userfeed);
    }

    // DELETE: api/UserFeed/5
    [HttpDelete("{id}")]
    public async Task<IActionResult> DeleteUserFeed(int? id)
    {
        var userfeed = await _context.UserFeeds.FindAsync(id);
        if (userfeed == null)
        {
            return NotFound();
        }

        _context.UserFeeds.Remove(userfeed);
        await _context.SaveChangesAsync();

        return NoContent();
    }

    private bool UserFeedExists(int? id)
    {
        return _context.UserFeeds.Any(e => e.Id == id);
    }
}
