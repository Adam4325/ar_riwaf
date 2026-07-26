namespace AlRiwaf.Data.Entities;

public class Order
{
    public int Id { get; set; }
    public int BuyerId { get; set; }
    public AppUser Buyer { get; set; } = null!;
    public int ShopId { get; set; }
    public Shop Shop { get; set; } = null!;
    /// <summary>Baru | Diproses | Mengantar | Selesai | Batal</summary>
    public string Status { get; set; } = OrderStatuses.Baru;
    public string AlamatKirim { get; set; } = string.Empty;
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public decimal Total { get; set; }
    public string MetodeBayar { get; set; } = "COD";
    public string Note { get; set; } = string.Empty;
    public bool StockDeducted { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public ICollection<OrderItem> Items { get; set; } = new List<OrderItem>();
    public ChatThread? ChatThread { get; set; }
}

public static class OrderStatuses
{
    public const string Baru = "Baru";
    public const string Diproses = "Diproses";
    public const string Mengantar = "Mengantar";
    public const string Selesai = "Selesai";
    public const string Batal = "Batal";
}
