using AlRiwaf.Api.Hubs;
using AlRiwaf.Api.Services;
using AlRiwaf.Data;
using AlRiwaf.Data.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/app/rides")]
public class AppRidesController(
    AppDbContext db,
    RideService rides,
    IFcmPushService fcm,
    IHubContext<RideHub> hub) : ControllerBase
{
    public record QuoteRequest(double PickupLat, double PickupLng, double DestLat, double DestLng);
    public record CreateRideRequest(
        double PickupLat, double PickupLng, string PickupLabel,
        double DestLat, double DestLng, string DestLabel,
        int? RadiusMeters);
    public record StatusRequest(string Status);
    public record LocationRequest(double Latitude, double Longitude, double? Speed = null, string? Addr = null);
    public record InfakRequest(decimal Amount);

    [HttpPost("quote")]
    public async Task<IActionResult> Quote([FromBody] QuoteRequest req)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();

        var rule = await rides.GetActiveFareAsync();
        var km = GeoMath.HaversineKm(req.PickupLat, req.PickupLng, req.DestLat, req.DestLng);
        var fare = RideService.CalcFare(rule, km);
        var radius = rides.ClampRadius(rule, null);
        return Ok(new
        {
            distanceKm = Math.Round(km, 3),
            fareAmount = fare,
            matchRadiusMeters = radius,
            baseFare = rule.BaseFare,
            perKm = rule.PerKm,
            minFare = rule.MinFare
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateRideRequest req)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();

        if (!await rides.EnsureProfileCompleteAsync(userId.Value))
            return BadRequest(new { message = "Lengkapi profil KYC dulu sebelum booking ojek." });

        var active = await db.RideOrders.AnyAsync(r =>
            r.PassengerId == userId.Value &&
            (r.Status == RideStatuses.Searching || r.Status == RideStatuses.Accepted
             || r.Status == RideStatuses.DriverArriving || r.Status == RideStatuses.InTrip));
        if (active)
            return BadRequest(new { message = "Anda masih punya perjalanan aktif." });

        var rule = await rides.GetActiveFareAsync();
        var km = GeoMath.HaversineKm(req.PickupLat, req.PickupLng, req.DestLat, req.DestLng);
        if (km < 0.05)
            return BadRequest(new { message = "Tujuan terlalu dekat." });

        var fare = RideService.CalcFare(rule, km);
        var radius = rides.ClampRadius(rule, req.RadiusMeters);

        var ride = new RideOrder
        {
            PassengerId = userId.Value,
            PickupLat = req.PickupLat,
            PickupLng = req.PickupLng,
            PickupLabel = string.IsNullOrWhiteSpace(req.PickupLabel) ? "Titik jemput" : req.PickupLabel.Trim(),
            DestLat = req.DestLat,
            DestLng = req.DestLng,
            DestLabel = string.IsNullOrWhiteSpace(req.DestLabel) ? "Tujuan" : req.DestLabel.Trim(),
            DistanceKm = Math.Round(km, 3),
            FareAmount = fare,
            Status = RideStatuses.Searching,
            PaymentMethod = "Cash",
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };
        db.RideOrders.Add(ride);
        await db.SaveChangesAsync();

        var drivers = await rides.FindNearbyDriverIdsAsync(ride.PickupLat, ride.PickupLng, radius);
        await rides.NotifyDriversOfferedAsync(ride, drivers);

        // Development: langsung assign driver seed (penjual1) agar emulator bisa lanjut
        var auto = await rides.TryDevAutoAssignAsync(ride);

        return Ok(new
        {
            ride = await rides.BuildRideDtoAsync(ride.Id),
            nearbyDrivers = drivers.Count,
            matchRadiusMeters = radius,
            devAutoAssign = auto
        });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();

        var ride = await db.RideOrders.FirstOrDefaultAsync(r => r.Id == id);
        if (ride is null) return NotFound();
        if (ride.PassengerId != userId && ride.DriverId != userId)
            return Forbid();

        if (ride.Status == RideStatuses.Searching)
            await rides.TryDevAutoAssignAsync(ride);

        return Ok(await rides.BuildRideDtoAsync(id));
    }

    [HttpGet("active")]
    public async Task<IActionResult> Active()
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();

        var ride = await db.RideOrders
            .Where(r =>
                (r.PassengerId == userId || r.DriverId == userId) &&
                (r.Status == RideStatuses.Searching || r.Status == RideStatuses.Accepted
                 || r.Status == RideStatuses.DriverArriving || r.Status == RideStatuses.InTrip
                 || (r.Status == RideStatuses.Completed && r.Infak == null)))
            .OrderByDescending(r => r.CreatedAt)
            .FirstOrDefaultAsync();

        if (ride is null) return Ok(new { ride = (object?)null });

        if (ride.Status == RideStatuses.Searching)
            await rides.TryDevAutoAssignAsync(ride);

        return Ok(new { ride = await rides.BuildRideDtoAsync(ride.Id) });
    }

    [HttpPost("{id:int}/accept")]
    public async Task<IActionResult> Accept(int id)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();

        var driver = await db.DriverProfiles.Include(d => d.Vehicle).Include(d => d.Presence)
            .FirstOrDefaultAsync(d => d.AppUserId == userId.Value);
        if (driver is null || driver.Status != DriverStatuses.Approved || driver.Vehicle is null)
            return BadRequest(new { message = "Driver tidak valid / belum isi kendaraan." });

        var busy = await db.RideOrders.AnyAsync(r =>
            r.DriverId == userId.Value &&
            (r.Status == RideStatuses.Accepted || r.Status == RideStatuses.DriverArriving || r.Status == RideStatuses.InTrip));
        if (busy) return BadRequest(new { message = "Anda masih menangani perjalanan lain." });

        var updated = await db.RideOrders
            .Where(r => r.Id == id && r.Status == RideStatuses.Searching && r.DriverId == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.DriverId, userId.Value)
                .SetProperty(r => r.Status, RideStatuses.Accepted)
                .SetProperty(r => r.AcceptedAt, DateTimeOffset.UtcNow)
                .SetProperty(r => r.UpdatedAt, DateTimeOffset.UtcNow));

        if (updated == 0)
            return Conflict(new { message = "Order sudah diambil driver lain." });

        if (driver.Presence is not null)
        {
            driver.Presence.IsOnline = false;
            driver.Presence.UpdatedAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync();
        }

        var ride = await db.RideOrders.FirstAsync(r => r.Id == id);
        await rides.BroadcastRideAsync(ride, "RideAccepted");
        await fcm.SendToUserAsync(ride.PassengerId, "Driver ditemukan",
            $"{driver.Vehicle.NomorPolisi} · {ride.DestLabel}",
            new Dictionary<string, string> { ["type"] = "ride_accepted", ["rideId"] = ride.Id.ToString() });

        return Ok(await rides.BuildRideDtoAsync(id));
    }

    [HttpPost("{id:int}/status")]
    public async Task<IActionResult> SetStatus(int id, [FromBody] StatusRequest req)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();

        var ride = await db.RideOrders.FirstOrDefaultAsync(r => r.Id == id);
        if (ride is null) return NotFound();
        if (ride.DriverId != userId && ride.PassengerId != userId)
            return Forbid();

        var next = req.Status?.Trim() ?? "";
        var allowed = next switch
        {
            RideStatuses.DriverArriving => ride.DriverId == userId && ride.Status == RideStatuses.Accepted,
            RideStatuses.InTrip => ride.DriverId == userId &&
                                  (ride.Status == RideStatuses.Accepted || ride.Status == RideStatuses.DriverArriving),
            RideStatuses.Cancelled => ride.Status is RideStatuses.Searching or RideStatuses.Accepted or RideStatuses.DriverArriving
                                     && (ride.PassengerId == userId || ride.DriverId == userId),
            _ => false
        };
        if (!allowed) return BadRequest(new { message = $"Tidak bisa ubah status ke {next}." });

        ride.Status = next;
        ride.UpdatedAt = DateTimeOffset.UtcNow;
        if (next == RideStatuses.InTrip) ride.StartedAt = DateTimeOffset.UtcNow;
        if (next == RideStatuses.Cancelled) ride.CancelledAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();

        await rides.BroadcastRideAsync(ride, "RideStatus");
        return Ok(await rides.BuildRideDtoAsync(id));
    }

    [HttpPost("{id:int}/location")]
    public async Task<IActionResult> PingLocation(int id, [FromBody] LocationRequest req)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();

        var ride = await db.RideOrders.FirstOrDefaultAsync(r => r.Id == id);
        if (ride is null) return NotFound();
        if (ride.DriverId != userId)
            return Forbid();
        if (ride.Status is not (RideStatuses.Accepted or RideStatuses.DriverArriving or RideStatuses.InTrip))
            return BadRequest(new { message = "Perjalanan tidak aktif." });

        var gpsTime = DateTimeOffset.UtcNow;
        db.RideLocationPings.Add(new RideLocationPing
        {
            RideOrderId = id,
            Latitude = req.Latitude,
            Longitude = req.Longitude,
            RecordedAt = gpsTime
        });
        await rides.UpsertLastPositionAsync(ride, req.Latitude, req.Longitude, gpsTime, req.Speed, req.Addr);
        await db.SaveChangesAsync();

        var payload = new { rideId = id, latitude = req.Latitude, longitude = req.Longitude, at = gpsTime };
        await hub.Clients.Group(RideHub.RideGroup(id)).SendAsync("DriverLocationPing", payload);
        await hub.Clients.Group(RideHub.UserGroup(ride.PassengerId)).SendAsync("DriverLocationPing", payload);

        return Ok(payload);
    }

    [HttpPost("{id:int}/complete")]
    public async Task<IActionResult> Complete(int id)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();

        var ride = await db.RideOrders.FirstOrDefaultAsync(r => r.Id == id);
        if (ride is null) return NotFound();
        if (ride.DriverId != userId)
            return Forbid();
        if (ride.Status != RideStatuses.InTrip && ride.Status != RideStatuses.DriverArriving && ride.Status != RideStatuses.Accepted)
            return BadRequest(new { message = "Status tidak bisa diselesaikan." });

        ride.Status = RideStatuses.Completed;
        ride.CompletedAt = DateTimeOffset.UtcNow;
        ride.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();

        await rides.BroadcastRideAsync(ride, "InfakRequested");
        await fcm.SendToUserAsync(ride.PassengerId, "Perjalanan selesai",
            $"Silakan berinfak (min Rp {RideService.MinInfak:N0}). Tarif Rp {ride.FareAmount:N0}.",
            new Dictionary<string, string> { ["type"] = "ride_infak", ["rideId"] = ride.Id.ToString() });

        return Ok(await rides.BuildRideDtoAsync(id));
    }

    /// <summary>Hanya Development + Ride:DevAutoAssign — simulasi gerak driver & progress status.</summary>
    [HttpPost("{id:int}/dev/simulate")]
    public async Task<IActionResult> DevSimulate(int id)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();
        if (!rides.IsDevAutoAssign)
            return BadRequest(new { message = "Dev simulate hanya aktif di Development." });

        var ride = await db.RideOrders.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id);
        if (ride is null) return NotFound();
        if (ride.PassengerId != userId && ride.DriverId != userId)
            return Forbid();

        var result = await rides.DevSimulateTickAsync(id);
        return result is null ? BadRequest(new { message = "Simulate gagal." }) : Ok(result);
    }

    [HttpPost("{id:int}/infak")]
    public async Task<IActionResult> Infak(int id, [FromBody] InfakRequest req)
    {
        var userId = AppUserContext.GetAppUserId(User);
        if (userId is null) return Unauthorized();

        var ride = await db.RideOrders.Include(r => r.Infak).FirstOrDefaultAsync(r => r.Id == id);
        if (ride is null) return NotFound();
        if (ride.PassengerId != userId) return Forbid();
        if (ride.Status != RideStatuses.Completed)
            return BadRequest(new { message = "Infak hanya setelah perjalanan selesai." });
        if (ride.Infak is not null)
            return BadRequest(new { message = "Infak sudah dibayar." });
        if (req.Amount < RideService.MinInfak)
            return BadRequest(new { message = $"Infak minimal Rp {RideService.MinInfak:N0}." });

        ride.Infak = new RideInfak
        {
            RideOrderId = id,
            Amount = Math.Round(req.Amount, 0),
            PaidAt = DateTimeOffset.UtcNow,
            EmailSent = false
        };
        await db.SaveChangesAsync();

        await rides.SendBillEmailAsync(ride, ride.Infak.Amount);
        ride.Infak.EmailSent = true;
        await db.SaveChangesAsync();

        await rides.BroadcastRideAsync(ride, "RideStatus");
        return Ok(await rides.BuildRideDtoAsync(id));
    }
}
