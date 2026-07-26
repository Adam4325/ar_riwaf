namespace AlRiwaf.Data.Entities;

public class Shop
{
    public int Id { get; set; }
    public int OwnerUserId { get; set; }
    public AppUser Owner { get; set; } = null!;
    public string NamaToko { get; set; } = string.Empty;
    public string Deskripsi { get; set; } = string.Empty;
    public string Alamat { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public string? LogoFile { get; set; }
    /// <summary>Pending | Approved | Rejected</summary>
    public string Status { get; set; } = ShopStatuses.Pending;
    public string? CatatanAdmin { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<Product> Products { get; set; } = new List<Product>();
}

public static class ShopStatuses
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Rejected = "Rejected";
}
