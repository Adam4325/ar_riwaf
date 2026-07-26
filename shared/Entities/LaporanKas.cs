namespace AlRiwaf.Data.Entities;

public class LaporanKas
{
    public int Id { get; set; }
    public int PeriodeBulan { get; set; }
    public int PeriodeTahun { get; set; }
    public decimal TotalMasuk { get; set; }
    public decimal TotalKeluar { get; set; }
    public decimal Saldo { get; set; }
    public string KetMasuk { get; set; } = string.Empty;
    public string KetKeluar { get; set; } = string.Empty;
    public string KetSaldo { get; set; } = string.Empty;
    public bool IsPublished { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
