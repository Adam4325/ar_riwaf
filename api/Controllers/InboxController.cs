using AlRiwaf.Api.Services;
using AlRiwaf.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/inbox")]
public class InboxController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int take = 50, CancellationToken ct = default)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();
        take = Math.Clamp(take, 1, 100);

        var items = await db.InboxMessages.AsNoTracking()
            .Where(m => m.AppUserId == userId)
            .OrderByDescending(m => m.CreatedAt)
            .Take(take)
            .Select(m => new
            {
                m.Id, m.Type, m.Title, m.Body, m.RefType, m.RefId, m.PayloadJson, m.IsRead, m.CreatedAt
            })
            .ToListAsync(ct);

        var unread = await db.InboxMessages.CountAsync(m => m.AppUserId == userId && !m.IsRead, ct);
        return Ok(new { unread, items });
    }

    [HttpGet("{id:long}")]
    public async Task<IActionResult> Detail(long id, CancellationToken ct)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();
        var m = await db.InboxMessages.FirstOrDefaultAsync(x => x.Id == id && x.AppUserId == userId, ct);
        if (m is null) return NotFound();
        if (!m.IsRead)
        {
            m.IsRead = true;
            await db.SaveChangesAsync(ct);
        }
        return Ok(new
        {
            m.Id, m.Type, m.Title, m.Body, m.RefType, m.RefId, m.PayloadJson, m.IsRead, m.CreatedAt
        });
    }

    [HttpPost("read-all")]
    public async Task<IActionResult> ReadAll(CancellationToken ct)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();
        await db.InboxMessages
            .Where(m => m.AppUserId == userId && !m.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.IsRead, true), ct);
        return Ok(new { message = "OK" });
    }
}
