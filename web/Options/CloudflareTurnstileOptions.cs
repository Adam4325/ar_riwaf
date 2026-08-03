namespace AlRiwaf.Web.Options;

public class CloudflareTurnstileOptions
{
    public const string SectionName = "CloudflareTurnstile";

    /// <summary>Jika false, widget tidak ditampilkan dan verifikasi dilewati.</summary>
    public bool Enabled { get; set; }

    public string SiteKey { get; set; } = string.Empty;
    public string SecretKey { get; set; } = string.Empty;

    /// <summary>Cloudflare always-pass test keys (dev).</summary>
    public static readonly string TestSiteKey = "1x00000000000000000000AA";
    public static readonly string TestSecretKey = "1x0000000000000000000000000000000AA";
}
