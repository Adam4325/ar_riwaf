using AlRiwaf.Api.Services;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/bazar/chat")]
public class BazarChatController(AppDbContext db, IFcmPushService fcm) : ControllerBase
{
    public record SendMessageRequest(string Body);

    [HttpGet("threads")]
    public async Task<IActionResult> Threads()
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Forbid();

        var threads = await db.ChatThreads.AsNoTracking()
            .Where(t => t.BuyerId == userId || t.ShopOwnerId == userId)
            .OrderByDescending(t => t.LastMessageAt)
            .Select(t => new
            {
                t.Id,
                t.OrderId,
                t.BuyerId,
                t.ShopOwnerId,
                t.LastMessageAt,
                OrderStatus = t.Order.Status,
                ShopName = t.Order.Shop.NamaToko,
                LastMessage = t.Messages.OrderByDescending(m => m.CreatedAt).Select(m => m.Body).FirstOrDefault()
            })
            .ToListAsync();

        return Ok(threads);
    }

    [HttpGet("threads/{id:int}/messages")]
    public async Task<IActionResult> Messages(int id, [FromQuery] int page = 1, [FromQuery] int pageSize = 50)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Forbid();

        var thread = await db.ChatThreads.FirstOrDefaultAsync(t => t.Id == id);
        if (thread is null) return NotFound();
        if (thread.BuyerId != userId && thread.ShopOwnerId != userId) return Forbid();

        if (page < 1) page = 1;
        if (pageSize is < 1 or > 100) pageSize = 50;

        var query = db.ChatMessages.AsNoTracking()
            .Where(m => m.ThreadId == id)
            .OrderByDescending(m => m.CreatedAt);

        var total = await query.CountAsync();
        var items = await query.Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
        items.Reverse();

        var unread = await db.ChatMessages
            .Where(m => m.ThreadId == id && m.SenderUserId != userId && !m.IsRead)
            .ToListAsync();
        foreach (var m in unread) m.IsRead = true;
        if (unread.Count > 0) await db.SaveChangesAsync();

        return Ok(new { page, pageSize, totalItems = total, items });
    }

    [HttpPost("threads/{id:int}/messages")]
    public async Task<IActionResult> Send(int id, [FromBody] SendMessageRequest request)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Body))
            return BadRequest(new { message = "Pesan kosong." });

        var thread = await db.ChatThreads.FirstOrDefaultAsync(t => t.Id == id);
        if (thread is null) return NotFound();
        if (thread.BuyerId != userId && thread.ShopOwnerId != userId) return Forbid();

        var now = DateTimeOffset.UtcNow;
        var msg = new ChatMessage
        {
            ThreadId = thread.Id,
            SenderUserId = userId.Value,
            Body = request.Body.Trim(),
            IsRead = false,
            CreatedAt = now
        };
        db.ChatMessages.Add(msg);
        thread.LastMessageAt = now;
        await db.SaveChangesAsync();

        var peerId = thread.BuyerId == userId ? thread.ShopOwnerId : thread.BuyerId;
        await fcm.SendToUserAsync(peerId, "Pesan baru",
            msg.Body.Length > 80 ? msg.Body[..80] + "…" : msg.Body,
            new Dictionary<string, string>
            {
                ["type"] = "chat",
                ["thread_id"] = thread.Id.ToString(),
                ["order_id"] = thread.OrderId.ToString()
            });

        return Ok(msg);
    }
}
