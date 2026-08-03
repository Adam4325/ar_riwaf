namespace AlRiwaf.Data.Entities;

public class SiteSetting
{
    public int Id { get; set; }
    public string NamaMasjid { get; set; } = string.Empty;
    public string Tagline { get; set; } = string.Empty;
    public string Alamat { get; set; } = string.Empty;
    public string Telepon { get; set; } = string.Empty;
    public string? LogoFile { get; set; }
    public string DeskripsiFooter { get; set; } = string.Empty;
    public string LayananPengurus { get; set; } = string.Empty;
    public string CopyrightText { get; set; } = string.Empty;
    public string KotaShalat { get; set; } = "Jakarta";
    public string NegaraShalat { get; set; } = "Indonesia";
    /// <summary>file_name audio adzan di uploads/adzan/</summary>
    public string? AdzanFile { get; set; }

    /// <summary>Judul SEO (opsional). Kosong = NamaMasjid + Tagline.</summary>
    public string? SeoTitle { get; set; }
    /// <summary>Meta description untuk Google &amp; Open Graph.</summary>
    public string? SeoDescription { get; set; }
    /// <summary>Kata kunci dipisah koma (opsional).</summary>
    public string? SeoKeywords { get; set; }
    /// <summary>Base URL publik, contoh https://arroyuf.example.com (untuk sitemap &amp; canonical).</summary>
    public string? CanonicalBaseUrl { get; set; }

    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
