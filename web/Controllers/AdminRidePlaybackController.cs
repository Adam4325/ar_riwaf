using System.Globalization;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Web.Controllers;

[Authorize]
[Route("Admin/Ride/Playback")]
public class AdminRidePlaybackController(AppDbContext db) : Controller
{
    [HttpGet("")]
    public async Task<IActionResult> Index([FromQuery] int? driverId, [FromQuery] string? date)
    {
        ViewData["Title"] = "History Playback";
        ViewData["Subtitle"] = "Jejak last_position · Play All untuk putar ulang";
        ViewBag.PlaybackFull = true;

        var drivers = await db.DriverProfiles.AsNoTracking()
            .Where(d => d.Status == DriverStatuses.Approved)
            .OrderBy(d => d.AppUser.NamaLengkap)
            .Select(d => new PlaybackDriverOpt(d.AppUserId, d.AppUser.NamaLengkap, d.AppUser.Username))
            .ToListAsync();

        var fromTracks = await db.LastPositions.AsNoTracking()
            .Select(p => p.DriverId)
            .Distinct()
            .ToListAsync();
        var missing = fromTracks.Except(drivers.Select(d => d.Id)).ToList();
        if (missing.Count > 0)
        {
            var extra = await db.AppUsers.AsNoTracking()
                .Where(u => missing.Contains(u.Id))
                .Select(u => new PlaybackDriverOpt(u.Id, u.NamaLengkap, u.Username))
                .ToListAsync();
            drivers = drivers.Concat(extra).OrderBy(d => d.Nama).ToList();
        }

        if (!DateOnly.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            day = DateOnly.FromDateTime(DateTime.Now);

        return View("~/Views/Admin/Ride/Playback.cshtml", new PlaybackPageVm(drivers, driverId, day));
    }

    [HttpGet("Points")]
    public async Task<IActionResult> Points([FromQuery] int driverId, [FromQuery] string date)
    {
        if (!DateOnly.TryParse(date, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            return BadRequest(new { message = "Tanggal tidak valid (yyyy-MM-dd)." });

        var startLocal = day.ToDateTime(TimeOnly.MinValue);
        var endLocal = day.ToDateTime(new TimeOnly(23, 59, 59));
        var tz = TimeSpan.FromHours(7);
        var startUtc = new DateTimeOffset(startLocal, tz).ToUniversalTime();
        var endUtc = new DateTimeOffset(endLocal, tz).ToUniversalTime();

        var points = await db.LastPositions.AsNoTracking()
            .Where(p => p.DriverId == driverId && p.GpsTime >= startUtc && p.GpsTime <= endUtc)
            .OrderBy(p => p.GpsTime)
            .Select(p => new PlaybackPointDto(
                p.Id, p.DriverId, p.OrderId, p.UserId, p.JenisKendaraan,
                p.Lat, p.Lon, p.GpsTime, p.Addr, p.Speed))
            .ToListAsync();

        var summary = BuildSummary(points);
        var trips = BuildTrips(points);

        var driverName = await db.AppUsers.AsNoTracking()
            .Where(u => u.Id == driverId)
            .Select(u => u.NamaLengkap)
            .FirstOrDefaultAsync() ?? $"Driver #{driverId}";

        return Json(new
        {
            count = points.Count,
            driverName,
            date = day.ToString("yyyy-MM-dd"),
            summary,
            trips,
            points
        });
    }

    private static object BuildSummary(List<PlaybackPointDto> points)
    {
        if (points.Count == 0)
            return new { drivingMinutes = 0, totalKm = 0.0, parking = 0, trips = 0 };

        double totalKm = 0;
        double drivingSec = 0;
        var parkingStops = 0;
        var inPark = false;

        for (var i = 1; i < points.Count; i++)
        {
            var a = points[i - 1];
            var b = points[i];
            var dt = (b.GpsTime - a.GpsTime).TotalSeconds;
            if (dt < 0) dt = 0;
            if (dt > 3600) dt = 0; // loncat data, abaikan

            var km = HaversineKm(a.Lat, a.Lon, b.Lat, b.Lon);
            totalKm += km;

            var moving = b.Speed >= 3 || (dt > 0 && km / (dt / 3600.0) >= 3);
            if (moving) drivingSec += dt;

            if (!moving)
            {
                if (!inPark) { parkingStops++; inPark = true; }
            }
            else inPark = false;
        }

        if (points.Count == 1) parkingStops = 1;

        var trips = points.Select(p => p.OrderId).Distinct().Count();
        return new
        {
            drivingMinutes = (int)Math.Round(drivingSec / 60.0),
            totalKm = Math.Round(totalKm, 2),
            parking = parkingStops,
            trips
        };
    }

    private static List<object> BuildTrips(List<PlaybackPointDto> points)
    {
        return points
            .GroupBy(p => p.OrderId)
            .Select(g =>
            {
                var list = g.OrderBy(x => x.GpsTime).ToList();
                var start = list.First();
                var end = list.Last();
                var dur = end.GpsTime - start.GpsTime;
                var km = 0.0;
                for (var i = 1; i < list.Count; i++)
                    km += HaversineKm(list[i - 1].Lat, list[i - 1].Lon, list[i].Lat, list[i].Lon);

                return (object)new
                {
                    orderId = g.Key,
                    title = string.IsNullOrWhiteSpace(start.Addr) ? $"Order #{g.Key}" : start.Addr,
                    start = start.GpsTime,
                    end = end.GpsTime,
                    durationText = FormatDuration(dur),
                    points = list.Count,
                    km = Math.Round(km, 2),
                    jenis = start.JenisKendaraan
                };
            })
            .OrderBy(t => ((dynamic)t).start)
            .ToList();
    }

    private static string FormatDuration(TimeSpan t)
    {
        if (t.TotalHours >= 1)
            return $"{(int)t.TotalHours} jam {t.Minutes} menit";
        if (t.TotalMinutes >= 1)
            return $"{(int)t.TotalMinutes} menit";
        return $"{Math.Max(0, (int)t.TotalSeconds)} detik";
    }

    private static double HaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double R = 6371;
        static double Rad(double d) => d * Math.PI / 180;
        var dLat = Rad(lat2 - lat1);
        var dLon = Rad(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(Rad(lat1)) * Math.Cos(Rad(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return R * 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
    }
}

public record PlaybackDriverOpt(int Id, string Nama, string Username);
public record PlaybackPageVm(List<PlaybackDriverOpt> Drivers, int? DriverId, DateOnly Date);
public record PlaybackPointDto(
    long Id, int DriverId, int OrderId, int UserId, string JenisKendaraan,
    double Lat, double Lon, DateTimeOffset GpsTime, string? Addr, double Speed);
