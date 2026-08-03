using AlRiwaf.Data.Entities;

namespace AlRiwaf.Web.Models;

public class SeoMetaVm
{
    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string? Keywords { get; set; }
    public string CanonicalUrl { get; set; } = string.Empty;
    public string? OgImageUrl { get; set; }
    public string SiteName { get; set; } = string.Empty;
    public string OgType { get; set; } = "website";
    public string Locale { get; set; } = "id_ID";

    public static SeoMetaVm FromSetting(
        SiteSetting s,
        string requestBaseUrl,
        string path = "/",
        string? titleOverride = null,
        string? descriptionOverride = null,
        string? imageOverride = null,
        string ogType = "website")
    {
        var baseUrl = NormalizeBase(s.CanonicalBaseUrl) ?? NormalizeBase(requestBaseUrl) ?? "";
        var pathNorm = string.IsNullOrWhiteSpace(path) ? "/" : (path.StartsWith('/') ? path : "/" + path);
        var title = FirstNonEmpty(
            titleOverride,
            s.SeoTitle,
            string.IsNullOrWhiteSpace(s.Tagline) ? s.NamaMasjid : $"{s.NamaMasjid} - {s.Tagline}");
        var description = FirstNonEmpty(
            descriptionOverride,
            s.SeoDescription,
            s.DeskripsiFooter,
            s.Tagline,
            s.NamaMasjid);

        string? ogImage = imageOverride;
        if (string.IsNullOrWhiteSpace(ogImage) && !string.IsNullOrWhiteSpace(s.LogoFile))
            ogImage = Combine(baseUrl, $"/uploads/logo/{s.LogoFile}");

        return new SeoMetaVm
        {
            Title = Truncate(title, 70),
            Description = Truncate(description, 160),
            Keywords = string.IsNullOrWhiteSpace(s.SeoKeywords) ? null : s.SeoKeywords.Trim(),
            CanonicalUrl = Combine(baseUrl, pathNorm),
            OgImageUrl = ogImage,
            SiteName = s.NamaMasjid,
            OgType = ogType
        };
    }

    public static string? NormalizeBase(string? url)
    {
        if (string.IsNullOrWhiteSpace(url)) return null;
        return url.Trim().TrimEnd('/');
    }

    private static string Combine(string baseUrl, string path)
    {
        if (string.IsNullOrEmpty(baseUrl)) return path;
        if (path == "/") return baseUrl + "/";
        return baseUrl + path;
    }

    private static string FirstNonEmpty(params string?[] values)
    {
        foreach (var v in values)
        {
            if (!string.IsNullOrWhiteSpace(v)) return v.Trim();
        }
        return "";
    }

    private static string Truncate(string value, int max)
    {
        if (string.IsNullOrEmpty(value) || value.Length <= max) return value;
        return value[..(max - 1)].TrimEnd() + "…";
    }
}
