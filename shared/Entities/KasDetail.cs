namespace AlRiwaf.Data.Entities;

public class KasDetail
{
    public int Id { get; set; }
    /// <summary>Masuk | Keluar</summary>
    public string Tipe { get; set; } = KasTipe.Masuk;
    public string Nama { get; set; } = string.Empty;
    public DateOnly Tanggal { get; set; }
    public decimal Total { get; set; }
    public string Note { get; set; } = string.Empty;
    public string? FileName { get; set; }
    public bool IsPublished { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}

public static class KasTipe
{
    public const string Masuk = "Masuk";
    public const string Keluar = "Keluar";
}
