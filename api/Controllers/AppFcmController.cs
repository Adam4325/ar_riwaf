using AlRiwaf.Api.Services;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/app/fcm")]
public class AppFcmController(AppDbContext db) : ControllerBase
{
    public record RegisterTokenRequest(string Token, string? DeviceInfo);

    [HttpPost("register")]
    public async Task<IActionResult> Register([FromBody] RegisterTokenRequest request)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Forbid();
        if (string.IsNullOrWhiteSpace(request.Token))
            return BadRequest(new { message = "Token wajib." });

        var existing = await db.FcmTokens.FirstOrDefaultAsync(t => t.Token == request.Token);
        if (existing is not null)
        {
            existing.AppUserId = userId.Value;
            existing.DeviceInfo = request.DeviceInfo;
            existing.UpdatedAt = DateTimeOffset.UtcNow;
        }
        else
        {
            db.FcmTokens.Add(new FcmToken
            {
                AppUserId = userId.Value,
                Token = request.Token.Trim(),
                DeviceInfo = request.DeviceInfo,
                UpdatedAt = DateTimeOffset.UtcNow
            });
        }

        await db.SaveChangesAsync();
        return Ok(new { message = "Token tersimpan." });
    }
}
