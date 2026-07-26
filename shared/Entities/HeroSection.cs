namespace AlRiwaf.Data.Entities;

public class HeroSection
{
    public int Id { get; set; }
    public string BadgeText { get; set; } = string.Empty;
    public string TeksArab { get; set; } = string.Empty;
    public string Judul { get; set; } = string.Empty;
    public string Deskripsi { get; set; } = string.Empty;
    public string Cta1Teks { get; set; } = string.Empty;
    public string Cta1Url { get; set; } = string.Empty;
    public string Cta2Teks { get; set; } = string.Empty;
    public string Cta2Url { get; set; } = string.Empty;
    public string? BackgroundFile { get; set; }
    public bool IsActive { get; set; } = true;
    public int Urutan { get; set; }
}
