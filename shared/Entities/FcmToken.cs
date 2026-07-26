namespace AlRiwaf.Data.Entities;

public class FcmToken
{
    public int Id { get; set; }
    public int AppUserId { get; set; }
    public AppUser AppUser { get; set; } = null!;
    public string Token { get; set; } = string.Empty;
    public string? DeviceInfo { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
