using System.Collections.Concurrent;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;

namespace AlRiwaf.Web.Services;

public sealed class PrayerTimesService(HttpClient http, IMemoryCache cache, ILogger<PrayerTimesService> logger)
{
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Locks = new();

    public async Task<PrayerTimesDto?> GetTodayAsync(string city, string country, CancellationToken ct = default)
    {
        city = string.IsNullOrWhiteSpace(city) ? "Bogor" : city.Trim();
        country = string.IsNullOrWhiteSpace(country) ? "Indonesia" : country.Trim();
        var today = DateOnly.FromDateTime(DateTime.Now);
        var cacheKey = $"prayer:{city.ToLowerInvariant()}:{country.ToLowerInvariant()}:{today:yyyy-MM-dd}";

        if (cache.TryGetValue(cacheKey, out PrayerTimesDto? cached) && cached is not null)
            return cached;

        var gate = Locks.GetOrAdd(cacheKey, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            if (cache.TryGetValue(cacheKey, out cached) && cached is not null)
                return cached;

            var url =
                $"https://api.aladhan.com/v1/timingsByCity?city={Uri.EscapeDataString(city)}" +
                $"&country={Uri.EscapeDataString(country)}&method=11";

            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(8));

            var payload = await http.GetFromJsonAsync<AladhanResponse>(url, cts.Token);
            var t = payload?.Data?.Timings;
            if (t is null)
            {
                logger.LogWarning("Aladhan returned empty timings for {City}, {Country}", city, country);
                return null;
            }

            var dto = new PrayerTimesDto
            {
                City = city,
                Country = country,
                Date = today.ToString("yyyy-MM-dd"),
                Subuh = TrimHm(t.Fajr),
                Dzuhur = TrimHm(t.Dhuhr),
                Ashar = TrimHm(t.Asr),
                Maghrib = TrimHm(t.Maghrib),
                Isya = TrimHm(t.Isha),
                CachedAt = DateTimeOffset.Now
            };

            // Cache sampai akhir hari lokal (+ sedikit buffer), max 12 jam
            var endOfDay = DateTime.Today.AddDays(1).AddMinutes(5);
            var ttl = endOfDay - DateTime.Now;
            if (ttl < TimeSpan.FromMinutes(30)) ttl = TimeSpan.FromMinutes(30);
            if (ttl > TimeSpan.FromHours(12)) ttl = TimeSpan.FromHours(12);

            cache.Set(cacheKey, dto, ttl);
            return dto;
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Failed fetching prayer times for {City}, {Country}", city, country);
            return null;
        }
        finally
        {
            gate.Release();
        }
    }

    private static string TrimHm(string? value) =>
        string.IsNullOrWhiteSpace(value) ? "--:--" : value.Trim()[..Math.Min(5, value.Trim().Length)];

    private sealed class AladhanResponse
    {
        [JsonPropertyName("data")]
        public AladhanData? Data { get; set; }
    }

    private sealed class AladhanData
    {
        [JsonPropertyName("timings")]
        public AladhanTimings? Timings { get; set; }
    }

    private sealed class AladhanTimings
    {
        [JsonPropertyName("Fajr")] public string? Fajr { get; set; }
        [JsonPropertyName("Dhuhr")] public string? Dhuhr { get; set; }
        [JsonPropertyName("Asr")] public string? Asr { get; set; }
        [JsonPropertyName("Maghrib")] public string? Maghrib { get; set; }
        [JsonPropertyName("Isha")] public string? Isha { get; set; }
    }
}

public sealed class PrayerTimesDto
{
    public string City { get; set; } = "";
    public string Country { get; set; } = "";
    public string Date { get; set; } = "";
    public string Subuh { get; set; } = "--:--";
    public string Dzuhur { get; set; } = "--:--";
    public string Ashar { get; set; } = "--:--";
    public string Maghrib { get; set; } = "--:--";
    public string Isya { get; set; } = "--:--";
    public DateTimeOffset CachedAt { get; set; }
}
