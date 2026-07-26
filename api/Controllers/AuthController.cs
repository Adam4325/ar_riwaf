using AlRiwaf.Api.Services;
using AlRiwaf.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(AppDbContext db, JwtTokenService jwt) : ControllerBase
{
    public record LoginRequest(string Username, string Password);
    public record LoginResponse(string Token, string Username, string NamaLengkap, string LevelAkses, DateTime ExpiresAt);

    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login([FromBody] LoginRequest request)
    {
        var user = await db.Users.FirstOrDefaultAsync(u =>
            u.Username == request.Username && u.IsActive);

        if (user is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return Unauthorized(new { message = "Username atau password salah." });

        var (token, expires) = jwt.CreateAdminToken(user);
        return Ok(new LoginResponse(token, user.Username, user.NamaLengkap, user.LevelAkses, expires));
    }
}
