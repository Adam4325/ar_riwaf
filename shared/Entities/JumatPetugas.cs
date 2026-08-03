namespace AlRiwaf.Data.Entities;

/// <summary>Jadwal petugas shalat Jumat per tanggal.</summary>
public class JumatPetugas
{
    public int Id { get; set; }
    public DateOnly Tanggal { get; set; }
    public string Imam { get; set; } = string.Empty;
    public string Bilal { get; set; } = string.Empty;
    public string Muadzin { get; set; } = string.Empty;
    public string? Catatan { get; set; }
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
