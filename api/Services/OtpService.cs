using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Services;

public sealed class OtpService(AppDbContext db, IEmailSender mail, IConfiguration config, ILogger<OtpService> logger)
{
    public const int CodeLength = 6;
    public static readonly TimeSpan Ttl = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan SendCooldown = TimeSpan.FromSeconds(60);
    public const int MaxSendsPerWindow = 3;
    public static readonly TimeSpan SendWindow = TimeSpan.FromMinutes(15);
    public const int MaxVerifyAttempts = 5;

    private static readonly Regex EmailRx = new(
        @"^[^@\s]+@[^@\s]+\.[^@\s]+$",
        RegexOptions.Compiled | RegexOptions.IgnoreCase);

    public static bool IsValidEmail(string? email) =>
        !string.IsNullOrWhiteSpace(email) && email.Length <= 150 && EmailRx.IsMatch(email.Trim());

    public static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

    public static bool IsStrongPassword(string? password, out string message)
    {
        if (string.IsNullOrEmpty(password) || password.Length < 8)
        {
            message = "Password minimal 8 karakter.";
            return false;
        }
        if (!password.Any(char.IsLetter) || !password.Any(char.IsDigit))
        {
            message = "Password harus mengandung huruf dan angka.";
            return false;
        }
        message = string.Empty;
        return true;
    }

    public async Task<(bool Ok, string Message, string? DevCode)> IssueAsync(
        string email,
        string purpose,
        string? payloadJson,
        string? ip,
        CancellationToken ct = default)
    {
        email = NormalizeEmail(email);
        if (!IsValidEmail(email))
            return (false, "Format email tidak valid.", null);

        var now = DateTimeOffset.UtcNow;
        var recentSends = await db.EmailOtps.CountAsync(o =>
            o.Email == email && o.Purpose == purpose && o.CreatedAt >= now - SendWindow, ct);
        if (recentSends >= MaxSendsPerWindow)
            return (false, "Terlalu banyak permintaan OTP. Coba lagi dalam 15 menit.", null);

        var last = await db.EmailOtps
            .Where(o => o.Email == email && o.Purpose == purpose)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(ct);
        if (last is not null && now - last.CreatedAt < SendCooldown)
            return (false, $"Tunggu {SendCooldown.TotalSeconds:0} detik sebelum kirim ulang OTP.", null);

        // Invalidate OTP lama yang belum dipakai
        var open = await db.EmailOtps
            .Where(o => o.Email == email && o.Purpose == purpose && o.ConsumedAt == null && o.ExpiresAt > now)
            .ToListAsync(ct);
        foreach (var o in open)
            o.ConsumedAt = now;

        var code = GenerateNumericCode(CodeLength);
        var otp = new EmailOtp
        {
            Email = email,
            Purpose = purpose,
            CodeHash = HashCode(code),
            PayloadJson = payloadJson,
            ExpiresAt = now.Add(Ttl),
            AttemptCount = 0,
            RequestIp = ip,
            CreatedAt = now
        };
        db.EmailOtps.Add(otp);
        await db.SaveChangesAsync(ct);

        var subject = purpose == OtpPurposes.Register
            ? "Kode OTP Pendaftaran AL-RIWAF"
            : "Kode OTP Reset Password AL-RIWAF";

        var html = $"""
            <div style="font-family:sans-serif;max-width:480px;margin:auto;padding:24px;border:1px solid #e6eee9;border-radius:12px">
              <h2 style="color:#0F6B4C;margin:0 0 12px">AL-RIWAF</h2>
              <p>Kode OTP Anda:</p>
              <p style="font-size:32px;letter-spacing:8px;font-weight:800;color:#0A4D38;margin:16px 0">{code}</p>
              <p style="color:#5B6B62;font-size:13px">Berlaku {Ttl.TotalMinutes:0} menit. Jangan bagikan kode ini ke siapa pun.</p>
              <p style="color:#5B6B62;font-size:12px">Jika Anda tidak meminta kode ini, abaikan email ini.</p>
            </div>
            """;

        await mail.SendAsync(email, subject, html, ct);

        string? devCode = null;
        if (!mail.IsConfigured)
        {
            logger.LogInformation("OTP DEV ({Purpose}) {Email} = {Code}", purpose, email, code);
            // Hanya expose di Development agar UI/testing lokal tetap jalan tanpa SMTP
            if (string.Equals(config["ASPNETCORE_ENVIRONMENT"] ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT"),
                    "Development", StringComparison.OrdinalIgnoreCase)
                || string.Equals(config["Email:ExposeDevOtp"], "true", StringComparison.OrdinalIgnoreCase))
            {
                devCode = code;
            }
        }

        return (true, "OTP telah dikirim ke email (cek inbox/spam).", devCode);
    }

    public async Task<(bool Ok, string Message, EmailOtp? Otp)> VerifyAsync(
        string email,
        string purpose,
        string code,
        CancellationToken ct = default)
    {
        email = NormalizeEmail(email);
        code = (code ?? string.Empty).Trim();
        if (code.Length != CodeLength || !code.All(char.IsDigit))
            return (false, "Kode OTP tidak valid.", null);

        var now = DateTimeOffset.UtcNow;
        var otp = await db.EmailOtps
            .Where(o => o.Email == email && o.Purpose == purpose && o.ConsumedAt == null)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync(ct);

        if (otp is null)
            return (false, "OTP tidak ditemukan. Minta kode baru.", null);

        if (otp.ExpiresAt < now)
            return (false, "OTP sudah kedaluwarsa. Minta kode baru.", null);

        if (otp.AttemptCount >= MaxVerifyAttempts)
        {
            otp.ConsumedAt = now;
            await db.SaveChangesAsync(ct);
            return (false, "Terlalu banyak percobaan. Minta OTP baru.", null);
        }

        otp.AttemptCount++;
        if (!BCrypt.Net.BCrypt.Verify(code, otp.CodeHash))
        {
            await db.SaveChangesAsync(ct);
            var left = MaxVerifyAttempts - otp.AttemptCount;
            return (false, left > 0 ? $"Kode OTP salah. Sisa percobaan: {left}." : "OTP diblokir. Minta kode baru.", null);
        }

        otp.ConsumedAt = now;
        await db.SaveChangesAsync(ct);
        return (true, "OK", otp);
    }

    public static string HashCode(string code) => BCrypt.Net.BCrypt.HashPassword(code);

    private static string GenerateNumericCode(int length)
    {
        Span<byte> bytes = stackalloc byte[length];
        RandomNumberGenerator.Fill(bytes);
        var sb = new StringBuilder(length);
        for (var i = 0; i < length; i++)
            sb.Append((bytes[i] % 10).ToString());
        return sb.ToString();
    }

    public static string SerializePayload<T>(T payload) =>
        JsonSerializer.Serialize(payload, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.CamelCase });

    public static T? DeserializePayload<T>(string? json) =>
        string.IsNullOrWhiteSpace(json)
            ? default
            : JsonSerializer.Deserialize<T>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
}
