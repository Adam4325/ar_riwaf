using System.Net.Http.Json;
using System.Text.Json.Serialization;
using AlRiwaf.Web.Options;
using Microsoft.Extensions.Options;

namespace AlRiwaf.Web.Services;

public interface ITurnstileService
{
    bool IsEnabled { get; }
    string? SiteKey { get; }
    Task<(bool Ok, string? Error)> VerifyAsync(string? token, string? remoteIp, CancellationToken ct = default);
}

public class TurnstileService(
    HttpClient http,
    IOptions<CloudflareTurnstileOptions> options,
    ILogger<TurnstileService> logger) : ITurnstileService
{
    private readonly CloudflareTurnstileOptions _opt = options.Value;

    public bool IsEnabled =>
        _opt.Enabled
        && !string.IsNullOrWhiteSpace(_opt.SiteKey)
        && !string.IsNullOrWhiteSpace(_opt.SecretKey);

    public string? SiteKey => IsEnabled ? _opt.SiteKey : null;

    public async Task<(bool Ok, string? Error)> VerifyAsync(string? token, string? remoteIp, CancellationToken ct = default)
    {
        if (!IsEnabled)
            return (true, null);

        if (string.IsNullOrWhiteSpace(token))
            return (false, "Verifikasi keamanan wajib diisi. Centang Cloudflare Turnstile.");

        try
        {
            var form = new Dictionary<string, string>
            {
                ["secret"] = _opt.SecretKey,
                ["response"] = token
            };
            if (!string.IsNullOrWhiteSpace(remoteIp))
                form["remoteip"] = remoteIp!;

            using var content = new FormUrlEncodedContent(form);
            using var res = await http.PostAsync("https://challenges.cloudflare.com/turnstile/v0/siteverify", content, ct);
            if (!res.IsSuccessStatusCode)
            {
                logger.LogWarning("Turnstile siteverify HTTP {Status}", (int)res.StatusCode);
                return (false, "Gagal memverifikasi keamanan. Coba lagi.");
            }

            var body = await res.Content.ReadFromJsonAsync<TurnstileVerifyResponse>(cancellationToken: ct);
            if (body?.Success == true)
                return (true, null);

            var codes = body?.ErrorCodes is { Length: > 0 }
                ? string.Join(", ", body.ErrorCodes)
                : "unknown";
            logger.LogWarning("Turnstile ditolak: {Codes}", codes);
            return (false, "Verifikasi keamanan gagal. Muat ulang halaman dan coba lagi.");
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Turnstile verify error");
            return (false, "Tidak dapat menghubungi layanan keamanan. Coba lagi.");
        }
    }

    private sealed class TurnstileVerifyResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("error-codes")]
        public string[]? ErrorCodes { get; set; }
    }
}
