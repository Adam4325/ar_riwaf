using AlRiwaf.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace AlRiwaf.Web.Controllers;

[ApiController]
public class PrayerTimesController(PrayerTimesService prayerTimes) : ControllerBase
{
    /// <summary>Proxy + cache jadwal shalat (Aladhan). Browser memanggil endpoint ini, bukan Aladhan langsung.</summary>
    [HttpGet("/api/prayer-times")]
    [ResponseCache(NoStore = true, Duration = 0)]
    public async Task<IActionResult> Get([FromQuery] string? city, [FromQuery] string? country, CancellationToken ct)
    {
        var result = await prayerTimes.GetTodayAsync(city ?? "Bogor", country ?? "Indonesia", ct);
        if (result is null)
            return StatusCode(503, new { error = "Gagal memuat jadwal shalat. Coba lagi." });

        return Ok(new
        {
            city = result.City,
            country = result.Country,
            date = result.Date,
            cachedAt = result.CachedAt,
            timings = new
            {
                subuh = result.Subuh,
                dzuhur = result.Dzuhur,
                ashar = result.Ashar,
                maghrib = result.Maghrib,
                isya = result.Isya
            }
        });
    }
}
