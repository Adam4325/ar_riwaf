namespace AlRiwaf.Data.Entities;

public class StockMovement
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public Product Product { get; set; } = null!;
    public int ShopId { get; set; }
    /// <summary>In | Out | Adjust</summary>
    public string Tipe { get; set; } = StockMovementTypes.In;
    public int Qty { get; set; }
    public string Note { get; set; } = string.Empty;
    public int? RefOrderId { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public static class StockMovementTypes
{
    public const string In = "In";
    public const string Out = "Out";
    public const string Adjust = "Adjust";
}
