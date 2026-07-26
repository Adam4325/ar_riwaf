namespace AlRiwaf.Data.Entities;

public class Berita
{
    public int Id { get; set; }
    public string Judul { get; set; } = string.Empty;
    public string Ringkasan { get; set; } = string.Empty;
    public string Isi { get; set; } = string.Empty;
    public string? GambarFile { get; set; }
    public bool IsPublished { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
