namespace AlRiwaf.Data.Entities;

public class AppUser
{
    public int Id { get; set; }
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public bool EmailVerified { get; set; }
    public string PasswordHash { get; set; } = string.Empty;
    public string NamaLengkap { get; set; } = string.Empty;
    public string Telepon { get; set; } = string.Empty;
    /// <summary>Buyer | Seller (Seller = boleh ajukan toko)</summary>
    public string Role { get; set; } = AppUserRoles.Buyer;
    public bool IsActive { get; set; } = true;
    public DateTimeOffset? LockedUntil { get; set; }
    public int FailedLoginCount { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public Shop? Shop { get; set; }
    public UserProfile? Profile { get; set; }
    public DriverProfile? DriverProfile { get; set; }
    public ICollection<FcmToken> FcmTokens { get; set; } = new List<FcmToken>();
}

public static class AppUserRoles
{
    public const string Buyer = "Buyer";
    public const string Seller = "Seller";
}
