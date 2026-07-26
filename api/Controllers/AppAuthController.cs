using AlRiwaf.Api.Services;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Route("api/app/auth")]
public class AppAuthController(AppDbContext db, JwtTokenService jwt, OtpService otp) : ControllerBase
{
    public record RegisterStartRequest(
        string Email, string Username, string Password, string NamaLengkap, string? Telepon, string? Role);

    public record OtpConfirmRequest(string Email, string Otp);
    public record ForgotPasswordRequest(string Email);
    public record ResetPasswordRequest(string Email, string Otp, string NewPassword);
    public record LoginRequest(string Username, string Password);
    public record AuthResponse(
        string Token,
        string Username,
        string NamaLengkap,
        string Role,
        int? ShopId,
        string? ShopStatus,
        DateTime ExpiresAt,
        string? Email = null);

    private record RegisterPayload(
        string Username, string PasswordHash, string NamaLengkap, string Telepon, string Role);

    /// <summary>Step 1 daftar: validasi data + kirim OTP email (akun belum dibuat).</summary>
    [HttpPost("register/send-otp")]
    public async Task<IActionResult> RegisterSendOtp([FromBody] RegisterStartRequest request, CancellationToken ct)
    {
        if (!OtpService.IsValidEmail(request.Email))
            return BadRequest(new { message = "Email wajib dan harus valid." });
        if (string.IsNullOrWhiteSpace(request.Username) || request.Username.Trim().Length < 3)
            return BadRequest(new { message = "Username minimal 3 karakter." });
        if (!OtpService.IsStrongPassword(request.Password, out var pwdMsg))
            return BadRequest(new { message = pwdMsg });
        if (string.IsNullOrWhiteSpace(request.NamaLengkap))
            return BadRequest(new { message = "Nama lengkap wajib." });

        var email = OtpService.NormalizeEmail(request.Email);
        var username = request.Username.Trim().ToLowerInvariant();

        if (await db.AppUsers.AnyAsync(u => u.Username == username, ct))
            return Conflict(new { message = "Username sudah dipakai." });
        if (await db.AppUsers.AnyAsync(u => u.Email == email, ct))
            return Conflict(new { message = "Email sudah terdaftar." });

        var role = string.Equals(request.Role, AppUserRoles.Seller, StringComparison.OrdinalIgnoreCase)
            ? AppUserRoles.Seller
            : AppUserRoles.Buyer;

        var payload = OtpService.SerializePayload(new RegisterPayload(
            username,
            BCrypt.Net.BCrypt.HashPassword(request.Password),
            request.NamaLengkap.Trim(),
            request.Telepon?.Trim() ?? string.Empty,
            role));

        var (ok, message, devCode) = await otp.IssueAsync(
            email, OtpPurposes.Register, payload, HttpContext.Connection.RemoteIpAddress?.ToString(), ct);

        if (!ok) return BadRequest(new { message });

        return Ok(new
        {
            message,
            email,
            expiresInSeconds = (int)OtpService.Ttl.TotalSeconds,
            // Hanya terisi di Development tanpa SMTP
            devOtp = devCode
        });
    }

    /// <summary>Step 2 daftar: verifikasi OTP lalu buat akun + JWT.</summary>
    [HttpPost("register/confirm")]
    public async Task<ActionResult<AuthResponse>> RegisterConfirm([FromBody] OtpConfirmRequest request, CancellationToken ct)
    {
        var (ok, message, otpRow) = await otp.VerifyAsync(request.Email, OtpPurposes.Register, request.Otp, ct);
        if (!ok || otpRow is null) return BadRequest(new { message });

        var payload = OtpService.DeserializePayload<RegisterPayload>(otpRow.PayloadJson);
        if (payload is null)
            return BadRequest(new { message = "Data pendaftaran tidak valid. Mulai daftar ulang." });

        var email = OtpService.NormalizeEmail(request.Email);
        if (await db.AppUsers.AnyAsync(u => u.Username == payload.Username || u.Email == email, ct))
            return Conflict(new { message = "Akun sudah terdaftar. Silakan login." });

        var now = DateTimeOffset.UtcNow;
        var user = new AppUser
        {
            Username = payload.Username,
            Email = email,
            EmailVerified = true,
            PasswordHash = payload.PasswordHash,
            NamaLengkap = payload.NamaLengkap,
            Telepon = payload.Telepon,
            Role = payload.Role,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.AppUsers.Add(user);
        await db.SaveChangesAsync(ct);

        var (token, expires) = jwt.CreateAppToken(user, null, null);
        return Ok(new AuthResponse(token, user.Username, user.NamaLengkap, user.Role, null, null, expires, user.Email));
    }

    /// <summary>Kirim OTP reset password. Tidak membocorkan apakah email terdaftar.</summary>
    [HttpPost("password/forgot")]
    public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordRequest request, CancellationToken ct)
    {
        var generic = new
        {
            message = "Jika email terdaftar, kode OTP telah dikirim. Cek inbox/spam.",
            expiresInSeconds = (int)OtpService.Ttl.TotalSeconds
        };

        if (!OtpService.IsValidEmail(request.Email))
            return Ok(generic);

        var email = OtpService.NormalizeEmail(request.Email);
        var exists = await db.AppUsers.AnyAsync(u => u.Email == email && u.IsActive, ct);
        if (!exists)
            return Ok(generic);

        var (ok, message, devCode) = await otp.IssueAsync(
            email, OtpPurposes.ResetPassword, null, HttpContext.Connection.RemoteIpAddress?.ToString(), ct);

        // Rate-limit tetap dihormati, tapi pesan tetap generik bila gagal karena spam
        if (!ok && message.Contains("Tunggu", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message });
        if (!ok && message.Contains("Terlalu banyak", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message });

        return Ok(new
        {
            generic.message,
            generic.expiresInSeconds,
            devOtp = devCode
        });
    }

    /// <summary>Reset password setelah OTP valid.</summary>
    [HttpPost("password/reset")]
    public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordRequest request, CancellationToken ct)
    {
        if (!OtpService.IsStrongPassword(request.NewPassword, out var pwdMsg))
            return BadRequest(new { message = pwdMsg });

        var (ok, message, _) = await otp.VerifyAsync(request.Email, OtpPurposes.ResetPassword, request.Otp, ct);
        if (!ok) return BadRequest(new { message });

        var email = OtpService.NormalizeEmail(request.Email);
        var user = await db.AppUsers.FirstOrDefaultAsync(u => u.Email == email && u.IsActive, ct);
        if (user is null)
            return BadRequest(new { message = "Akun tidak ditemukan." });

        user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
        user.FailedLoginCount = 0;
        user.LockedUntil = null;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        return Ok(new { message = "Password berhasil diubah. Silakan login." });
    }

    [HttpPost("login")]
    public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest request, CancellationToken ct)
    {
        var key = request.Username.Trim().ToLowerInvariant();
        var user = await db.AppUsers
            .Include(u => u.Shop)
            .FirstOrDefaultAsync(u => (u.Username == key || u.Email == key) && u.IsActive, ct);

        if (user is null)
            return Unauthorized(new { message = "Username/email atau password salah." });

        if (user.LockedUntil is not null && user.LockedUntil > DateTimeOffset.UtcNow)
            return Unauthorized(new { message = "Akun terkunci sementara karena terlalu banyak gagal login. Coba lagi nanti." });

        if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
        {
            user.FailedLoginCount++;
            if (user.FailedLoginCount >= 5)
            {
                user.LockedUntil = DateTimeOffset.UtcNow.AddMinutes(15);
                user.FailedLoginCount = 0;
            }
            user.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            return Unauthorized(new { message = "Username/email atau password salah." });
        }

        user.FailedLoginCount = 0;
        user.LockedUntil = null;
        user.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync(ct);

        var (token, expires) = jwt.CreateAppToken(user, user.Shop?.Id, user.Shop?.Status);
        return Ok(new AuthResponse(
            token, user.Username, user.NamaLengkap, user.Role,
            user.Shop?.Id, user.Shop?.Status, expires, user.Email));
    }

    /// <summary>Endpoint lama dinonaktifkan — wajib OTP email.</summary>
    [HttpPost("register")]
    public IActionResult RegisterLegacy() =>
        BadRequest(new { message = "Pendaftaran wajib verifikasi OTP email. Gunakan /register/send-otp lalu /register/confirm." });
}
