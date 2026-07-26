namespace AlRiwaf.Data.Entities;

public class DonasiSetting
{
    public int Id { get; set; }
    public string Judul { get; set; } = string.Empty;
    public string Deskripsi { get; set; } = string.Empty;
    public string? QrisFile { get; set; }
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
