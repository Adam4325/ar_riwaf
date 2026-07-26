namespace AlRiwaf.Data.Entities;

public class ProgramItem
{
    public int Id { get; set; }
    public string Kategori { get; set; } = string.Empty;
    public string Judul { get; set; } = string.Empty;
    public string Deskripsi { get; set; } = string.Empty;
    public string? IconFile { get; set; }
    public string Jadwal { get; set; } = string.Empty;
    public string Lokasi { get; set; } = string.Empty;
    public int Urutan { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
