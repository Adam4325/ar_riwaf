namespace AlRiwaf.Data.Entities;

public static class OtpPurposes
{
    public const string Register = "Register";
    public const string ResetPassword = "ResetPassword";
}

/// <summary>
/// OTP email sekali pakai. Kode disimpan sebagai hash (bukan plaintext).
/// </summary>
public class EmailOtp
{
    public long Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string Purpose { get; set; } = string.Empty;
    public string CodeHash { get; set; } = string.Empty;
    /// <summary>Payload aman (JSON) untuk register pending — password sudah di-hash.</summary>
    public string? PayloadJson { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public int AttemptCount { get; set; }
    public DateTimeOffset? ConsumedAt { get; set; }
    public string? RequestIp { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
